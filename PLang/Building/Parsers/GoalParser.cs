using LightInject;
using Newtonsoft.Json;
using PLang.Building.Model;
using PLang.Container;
using PLang.Exceptions;
using PLang.Interfaces;
using PLang.Runtime;
using PLang.Utils;
using Sprache;
using System.Text.RegularExpressions;
using Instruction = PLang.Building.Model.Instruction;

namespace PLang.Building.Parsers
{
	public interface IGoalParser
	{
		List<Goal> GetGoals(bool force = false);
		List<Goal> GetGoalFilesToBuild(bool force = false);
		List<Goal> ParseGoalFile(string goalFileAbsolutePath, bool isOS = false);
		List<App> GetApps(bool includeOs = true);
	}

	public class GoalParser : IGoalParser
	{
		private readonly IServiceContainer container;
		private readonly IPLangFileSystem fileSystem;
		private readonly ISettings settings;
		private readonly ILogger logger;
		private List<Goal> goals = null!;
		private string builderVersion;

		public GoalParser(IServiceContainer container, IPLangFileSystem fileSystem, ISettings settings, ILogger logger)
		{
			this.container = container;
			this.fileSystem = fileSystem;
			this.settings = settings;
			this.logger = logger;

			this.builderVersion = PlangHelper.GetVersion();
		
		}

		public List<Goal> GetGoals(bool force = false)
		{
			if (!force && goals != null && goals.Count > 0) return goals;

			List<Goal> goalsLoading = new();

			foreach (var file in FindGoalFiles(fileSystem.GoalsPath))
			{
				goalsLoading.AddRange(ParseGoalFile(file));
			}

			goals = goalsLoading;
			return goals;
		}

		/// <summary>
		/// The app's goal files. A folder that is not the app's is never entered, so the app folder can be far up the
		/// tree, even "/": hidden folders, apps, the plang installation, the folders the OS makes up, a link back to a
		/// folder it is in, and a folder this user may not read.
		/// </summary>
		private IEnumerable<string> FindGoalFiles(string root)
		{
			// With these a folder this user may not read gives nothing instead of an error.
			var inFolder = new EnumerationOptions();
			var folders = new Queue<(string Path, string[] Above)>();
			folders.Enqueue((root, []));
			while (folders.TryDequeue(out var folder))
			{
				var files = fileSystem.Directory.GetFiles(folder.Path, "*.goal", inFolder);
				var subFolders = fileSystem.Directory.GetDirectories(folder.Path, "*", inFolder);

				// Only the part below the app folder says whether something is hidden: the app itself may
				// live under a dot folder such as ~/.claude/botapp.
				foreach (var file in files.Where(file => !IsInHiddenFolder(file, root))) yield return file;

				foreach (var subFolder in subFolders)
				{
					if (IsInHiddenFolder(subFolder, root) || IsInAppsFolder(subFolder, root) || PathHelper.IsPlangInstallation(subFolder, fileSystem) || IsMadeByOs(subFolder)) continue;

					var link = new System.IO.DirectoryInfo(subFolder).LinkTarget == null ? null
						: System.IO.Directory.ResolveLinkTarget(subFolder, true)?.FullName;
					string[] above = [.. folder.Above, folder.Path];
					if (link != null && above.Any(a => PathHelper.IsSameOrInside(a, link))) continue;

					if (IsAnotherApp(subFolder, root))
					{
						logger.LogWarning("{Folder} has its own .build, so it is an app of its own and is not built here", subFolder);
						continue;
					}

					folders.Enqueue((subFolder, above));
				}
			}
		}

		// A folder that was built by itself, and never as a part of this app, is an app of its own. One this app has
		// built before stays its own, also when someone has since run a build in it.
		private static bool IsAnotherApp(string folder, string root)
		{
			var relative = folder.Substring(root.TrimEnd(Path.DirectorySeparatorChar).Length).TrimStart(Path.DirectorySeparatorChar);
			return System.IO.Directory.Exists(Path.Join(folder, ".build")) && !System.IO.Directory.Exists(Path.Join(root, ".build", relative));
		}

		// What the OS puts under "/" itself holds no files of an app, and some of it never ends.
		private static bool IsMadeByOs(string folder)
		{
			return !OperatingSystem.IsWindows() && folder is "/proc" or "/sys" or "/dev";
		}

		// /apps and /app hold other apps, each with its own .build and .db, and are built on their own.
		// The whole folder name is compared, so /application is an ordinary folder.
		private static bool IsInAppsFolder(string file, string rootPath)
		{
			var relative = file.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase) ? file.Substring(rootPath.Length) : file;
			var first = relative.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
			return string.Equals(first, "apps", StringComparison.OrdinalIgnoreCase) || string.Equals(first, "app", StringComparison.OrdinalIgnoreCase);
		}

		private static bool IsInHiddenFolder(string file, string rootPath)
		{
			// The separator before the first folder stays, also when the root is "/".
			rootPath = rootPath.TrimEnd(Path.DirectorySeparatorChar);
			var relative = file.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase) ? file.Substring(rootPath.Length) : file;
			return relative.Contains(Path.DirectorySeparatorChar + ".");
		}

		public void CheckGoals()
		{
			if (goals == null) goals = GetGoals();
		}

		public List<Goal> GetEventGoals()
		{
			CheckGoals();
			return goals.Where(p => p.IsEvent).ToList();
		}

		public List<Goal> ParseGoalFile(string goalFileAbsolutePath, bool isSystem = false)
		{
			if (fileSystem.Path.GetExtension(goalFileAbsolutePath) != ".goal")
			{
				throw new Exception($"The file {goalFileAbsolutePath} is not a goal file. It should end with .goal");
			}
			Goal? currentGoal = null;
			var content = fileSystem.File.ReadAllText(goalFileAbsolutePath);

			var goalHash = content.ComputeKeccack();

			content = content.Replace("\t", "    ");

			var (rootPath, rootBuildPath) = GetRootPaths(goalFileAbsolutePath);

			var appName = "";
			if (isSystem)
			{
				rootPath = fileSystem.SystemDirectory;
				rootBuildPath = fileSystem.Path.Join(fileSystem.SystemDirectory, ".build");
			}

			var appPath = $"{Path.DirectorySeparatorChar}apps{Path.DirectorySeparatorChar}";
			// The apps folder of the installation, also when the installation itself lies under a folder called apps.
			if (isSystem && goalFileAbsolutePath.WithoutRoot(fileSystem.SystemDirectory).Contains(appPath))
			{
				var replacedPath = Path.Join(fileSystem.SystemDirectory, appPath);
				var folderAndFile = goalFileAbsolutePath.Replace($"{replacedPath}", "");
				appName = folderAndFile.Substring(0, folderAndFile.IndexOf(Path.DirectorySeparatorChar));

				rootPath = fileSystem.Path.Join(replacedPath, appName);
				rootBuildPath = fileSystem.Path.Join(replacedPath, appName, ".build");

			}
			if (!Path.IsPathFullyQualified(rootPath))
			{
				throw new Exception("not qualitfied");
			}
			if (!Path.IsPathFullyQualified(rootBuildPath))
			{
				throw new Exception("not qualitfied .build");
			}
			(content, var injections) = HandleInjections(content, true);

			var stepParser = from indent in Parse.WhiteSpace.Many()
							 from dash in Parse.Char('-').Once()
							 from stepText in Parse.AnyChar.Except(Parse.LineEnd).Many().Text()
							 select new GoalStep
							 {
								 Text = stepText.Trim(),
								 Indent = indent.Count(),
							 };

			var multiLineComment = from open in Parse.String("/*").Token()
								   from commentContent in Parse.CharExcept('*').Or(Parse.Char('*').Except(Parse.Char('/'))).Many().Text()
								   from close in Parse.String("*/").Token()
								   select commentContent.Trim();

			var commentParser = from slash in Parse.Char('/')
								from commentText in Parse.AnyChar.Except(Parse.LineEnd).Many().Text()
								select commentText.Trim();

			var goalParser = from goalText in Parse.AnyChar.Except(Parse.LineEnd).Many().Text()
							 from comment in Parse.LineEnd.Then(_ => commentParser).Optional()
							 select new Goal { GoalName = goalText.Trim(), Comment = comment.GetOrDefault() };




			var lines = content.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

			var goals = new List<Goal>();

			string? goalComment = null;
			string? stepComment = null;
			string? uncertainComment = null;
			bool whitespace = false;
			int stepNr = 1;
			for (int i = 0; i < lines.Length; i++)
			{
				var line = lines[i];
				if (string.IsNullOrWhiteSpace(line))
				{
					whitespace = true;
					continue;
				}
				if (line.TrimStart().StartsWith("/*"))
				{
					for (int b = i; b < lines.Length; b++)
					{
						uncertainComment += lines[b].Trim() + "\n";
						if (lines[b].TrimEnd().EndsWith("*/"))
						{
							i = b;
							break;
						}
					}

					continue;
				}
				else if (line.TrimStart().StartsWith("/"))
				{
					var comment = commentParser.Parse(line.Trim());
					if (whitespace)
					{
						if (!string.IsNullOrEmpty(uncertainComment)) { uncertainComment += ". "; }
						uncertainComment = comment;
					}
					if (currentGoal != null)
					{
						if (!string.IsNullOrEmpty(stepComment)) { stepComment += ". "; }
						stepComment = comment;
					}
					else if (currentGoal == null)
					{
						if (!string.IsNullOrEmpty(goalComment)) { goalComment += ". "; }
						goalComment += comment;
					}
					continue;
				}

				if (line.TrimStart().StartsWith("-"))
				{
					var step = stepParser.Parse(line);
					if (step == null) continue;

					step.Comment = uncertainComment ?? stepComment;
					step.Execute = step.Indent == 0;


					step.Goal = currentGoal;
					step.LineNumber = (i + 1);
					step.Number = stepNr++;

					if (step.Indent % 4 != 0)
					{
						step.RelativeGoalPath = goalFileAbsolutePath.WithoutRoot(rootPath);

						throw new BuilderStepException($"Indentation of step {step.Text} is not correct. Indentation must be a multiple of 4", step);
					}

					currentGoal?.GoalSteps.Add(step);
					stepComment = null;
					uncertainComment = null;
					continue;
				}

				if (line.StartsWith(" ") || line.StartsWith('\t'))
				{
					if (currentGoal == null) throw new Exception("Did you forget to name your goal?");

					var step = currentGoal.GoalSteps.LastOrDefault();
					if (step != null)
					{
						step.Text += '\n' + line;
						continue;
					}
					else
					{
						//currentGoal.Text += ('\n' + line).TrimEnd();
					}
				}

				currentGoal = goalParser.Parse(line);
				currentGoal.Comment = uncertainComment ?? goalComment;
				//currentGoal.Text = line;
				goalComment = null;
				uncertainComment = null;
				stepNr = 0;
				currentGoal.GoalSteps = new List<GoalStep>();

				goals.Add(currentGoal);
				if (goals.Count > 1)
				{
					currentGoal.SetParsedParentGoal(goals[0]);
				}
			}
			
			string escapedPath = goalFileAbsolutePath.Replace(" ", "%20");
			if (goals.Count() == 0)
			{
				logger.LogWarning($@"No goal defined in ""file:///{escapedPath}"". Are you missing a goal name in the goal file?");
			}

			if (goals.FirstOrDefault(p => p.GoalSteps.Count == 0) != null)
			{
				logger.LogWarning($@"Steps not defined in ""file:///{escapedPath}"". Did you forget to create steps in a goal?");
			}

			var setupOnceDictionary = settings.GetOrDefault<Dictionary<string, DateTime>>(typeof(Engine), "SetupRunOnce", new());
			var goalsWithSameName = goals.GroupBy(p => p.GoalName).Where(p => p.Count() > 1).FirstOrDefault();
			if (goalsWithSameName != null)
			{
				var goalWithSameName = goalsWithSameName.FirstOrDefault();
				throw new BuilderException($"Goal '{goalWithSameName.GoalName}' is defined two times in {goalFileAbsolutePath}. Each goal must have unique name");
			}
			var basePrFolder = "";
			var basePrGoalFolder = "";

			for (int i = 0; i < goals.Count; i++)
			{
				string prFileAbsolutePath;
				var goal = goals[i];

				if (i == 0)
				{
					prFileAbsolutePath = Path.Join(GetBuildPathOfGoalFile(goalFileAbsolutePath, rootPath, rootBuildPath), ISettings.GoalFileName);
					goal.Visibility = Visibility.Public;
				}
				else
				{
					prFileAbsolutePath = Path.Join(GetBuildPathOfGoalFile(goalFileAbsolutePath, rootPath, rootBuildPath), goals[i].GoalName, ISettings.GoalFileName);
					goal.Visibility = Visibility.Private;

				}
				goal.AppName = "/apps/" + appName;
				goal.AbsoluteAppStartupFolderPath = rootPath;
				goal.Hash = goal.GetGoalAsString().ComputeKeccack();

				goal.GoalFileName = Path.GetFileName(goalFileAbsolutePath);
				goal.PrFileName = Path.GetFileName(prFileAbsolutePath);
				goal.AbsoluteGoalPath = goalFileAbsolutePath;
				goal.AbsoluteGoalFolderPath = Path.GetDirectoryName(goalFileAbsolutePath);
				goal.RelativeGoalPath = goalFileAbsolutePath.WithoutRoot(rootPath);
				goal.RelativeGoalFolderPath = Path.GetDirectoryName(goal.RelativeGoalPath);

				goal.AbsolutePrFilePath = prFileAbsolutePath;
				goal.AbsolutePrFolderPath = Path.GetDirectoryName(prFileAbsolutePath);
				goal.RelativePrPath = Path.Join(".build", prFileAbsolutePath.Replace(rootBuildPath, ""));
				goal.RelativePrFolderPath = Path.GetDirectoryName(goal.RelativePrPath);

				if (i > 0)
				{
					goals[0].SubGoals.Add(goal.RelativePrPath);
					goal.SetParsedParentGoal(goals[0]);
				}

				if (!goal.AbsolutePrFilePath.StartsWith("c:") && goal.AbsolutePrFilePath.Contains("c:"))
				{
					throw new Exception($"Absolute path contains c in wrong place: {goal.AbsolutePrFilePath}");
				}

				if (goal.RelativeGoalPath.Contains("c:"))
				{
					throw new Exception($"Relative path contains full path: {goal.RelativeGoalPath}");
				}
				//check if goal inside of goal is named same as base folder
				if (i == 0)
				{
					basePrFolder = Path.GetDirectoryName(goal.RelativePrFolderPath);
					basePrGoalFolder = goal.RelativePrFolderPath;
				}
				else
				{
					if (Path.Join(basePrFolder, goal.GoalName) == basePrGoalFolder)
					{
						throw new Exception($"The goal {goal.GoalName} is named the same the the goal file {goal.RelativeGoalPath}. {goal.GoalName} MUST be the first goal in the file. Either rename goal file or goal.");
					}
				}
				if (injections.Count > 0)
				{
					foreach (var injection in injections)
					{
						var inj = new Injections(injection.Key, injection.Value, true, null, null);
						inj.AtSignInjection = true;
						goal.Injections.Add(inj);
					}

				}

				goal.IsSetup = GoalHelper.IsSetup(goal);
				goal.IsEvent = GoalHelper.IsEvent(goal);

				var prevBuildGoal = JsonHelper.ParseFilePath<Goal>(fileSystem, prFileAbsolutePath);
				if (!goal.IsEvent || prevBuildGoal == null)
				{
					goal.HasChanged = true;
				}

				if (prevBuildGoal != null)
				{

					goal.Description = prevBuildGoal.Description;
					goal.IncomingVariablesRequired = prevBuildGoal.IncomingVariablesRequired;
					goal.DataSourceName = prevBuildGoal.DataSourceName;
					goal.IsSystem = isSystem;
					goal.BuilderVersion = prevBuildGoal.BuilderVersion;
					goal.HasChanged = prevBuildGoal.Text != goal.Text;

					foreach (var injection in prevBuildGoal.Injections)
					{
						if (goal.Injections.FirstOrDefault(p => p.Type == injection.Type && p.Path == injection.Path) == null)
						{
							goal.Injections.Add(injection);
						}
					}
				}

				for (int b = 0; b < goals[i].GoalSteps.Count; b++)
				{
					goals[i].GoalSteps[b].Index = b;
					goals[i].GoalSteps[b].Number = b + 1;
					goals[i].GoalSteps[b].RelativeGoalPath = goal.RelativeGoalPath;
					goals[i].GoalSteps[b].IsEvent = goal.IsEvent;
					goals[i].GoalSteps[b].HasChanged = true;

					if (prevBuildGoal == null) continue;

					var prevStep = prevBuildGoal.GoalSteps.FirstOrDefault(p => p.Text == goals[i].GoalSteps[b].Text && p.LineNumber == goals[i].GoalSteps[b].LineNumber);
					if (prevStep == null)
					{
						prevStep = prevBuildGoal.GoalSteps.FirstOrDefault(p => p.Text == goals[i].GoalSteps[b].Text);
						if (prevStep == null) continue;
					}


					goals[i].GoalSteps[b].EventBinding = prevStep.EventBinding;
					goals[i].GoalSteps[b].Generated = prevStep.Generated;

					var absolutePrStepFilePath = fileSystem.Path.Join(goal.AbsolutePrFolderPath, prevStep.PrFileName);
					var instruction = JsonHelper.ParseFilePath<Instruction>(fileSystem, absolutePrStepFilePath);

					if (instruction == null)
					{
						// since events are different than regular steps 
						// there is this if statement, events system should be standard like steps, future TODO
						if (!goals[i].GoalSteps[b].IsEvent)
						{							
							goals[i].IsValid = false;
							goals[i].HasChanged = true;
						}
						continue;
					}

					// todo: this HasChange is not good enough, function might have change
					// should validate hash of file and the signature also.
					// it should allow modifying of function just give warning.
					goals[i].GoalSteps[b].HasChanged = HasChanged(goals[i].GoalSteps[b], prevStep, instruction);
					if (goals[i].GoalSteps[b].HasChanged) goals[i].HasChanged = true;

					goals[i].GoalSteps[b].PrFileName = prevStep.PrFileName;
					goals[i].GoalSteps[b].RelativePrPath = Path.Join(goal.RelativePrFolderPath, prevStep.PrFileName);
					goals[i].GoalSteps[b].AbsolutePrFilePath = absolutePrStepFilePath;
					goals[i].GoalSteps[b].Number = prevStep.Number;
					goals[i].GoalSteps[b].LlmRequest = prevStep.LlmRequest;
					goals[i].GoalSteps[b].Hash = prevStep.Hash;

					goals[i].GoalSteps[b].Description = prevStep.Description;
					goals[i].GoalSteps[b].WaitForExecution = prevStep.WaitForExecution;
					goals[i].GoalSteps[b].ErrorHandlers = prevStep.ErrorHandlers;
					goals[i].GoalSteps[b].CancellationHandler = prevStep.CancellationHandler;
					goals[i].GoalSteps[b].CacheHandler = prevStep.CacheHandler;

					goals[i].GoalSteps[b].PrFileName = prevStep.PrFileName;
					goals[i].GoalSteps[b].ModuleType = prevStep.ModuleType;
					goals[i].GoalSteps[b].Name = prevStep.Name;
					goals[i].GoalSteps[b].UserIntent = prevStep.UserIntent;
					goals[i].GoalSteps[b].RunOnce = prevStep.RunOnce;

					var prFile = fileSystem.File.ReadAllText(absolutePrStepFilePath);
					goals[i].GoalSteps[b].PrFile = JsonConvert.DeserializeObject(prFile);


					if (setupOnceDictionary != null && goals[i].GoalSteps[b].RunOnce && setupOnceDictionary.ContainsKey(goals[i].GoalSteps[b].RelativePrPath))
					{
						goals[i].GoalSteps[b].Executed = setupOnceDictionary[goals[i].GoalSteps[b].RelativePrPath];
					}

					if (prevStep.Text.Trim() != goals[i].GoalSteps[b].Text.Trim())
					{
						goals[i].GoalSteps[b].PreviousText = prevStep.Text;
					}


					prevStep = prevBuildGoal.GoalSteps.FirstOrDefault(p => goals[i].GoalSteps[b].Text.Trim().StartsWith("/") && p.Text == goals[i].GoalSteps[b].Text.Trim().TrimStart('/'));
					if (prevStep != null)
					{
						goals[i].GoalSteps[b].Execute = false;
					}
				}
			}


			return goals;
		}

		private (string, string) GetRootPaths(string goalFileAbsolutePath)
		{
			string rootPath = fileSystem.RootDirectory;
			string rootBuildPath = fileSystem.BuildPath;

			// Only a folder "apps" below the app folder holds other apps: the app itself may live under one.
			var belowRoot = goalFileAbsolutePath.WithoutRoot(rootPath);

			// Find the position of "\apps\" in the path
			int appsIndex = belowRoot.IndexOf($"{Path.DirectorySeparatorChar}apps{Path.DirectorySeparatorChar}");

			if (appsIndex == -1) return (rootPath, rootBuildPath);
			appsIndex += goalFileAbsolutePath.Length - belowRoot.Length;

			// Get everything up to and including "\apps\"
			string pathUpToApps = goalFileAbsolutePath.Substring(0, appsIndex + 6); // +6 for "\apps\"

			// Get the remaining path after "\apps\"
			string remainingPath = goalFileAbsolutePath.Substring(appsIndex + 6);

			// Extract the first folder name after "apps"
			int nextSeparator = remainingPath.IndexOf(Path.DirectorySeparatorChar);
			string appFolderName = nextSeparator > 0
				? remainingPath.Substring(0, nextSeparator)
				: remainingPath;

			// Construct the new paths
			rootPath = Path.Combine(pathUpToApps, appFolderName);
			rootBuildPath = Path.Combine(rootPath, ".build");

			return (rootPath, rootBuildPath);
		}

		private bool HasChanged(GoalStep goalStep, GoalStep prevStep, Instruction instruction)
		{
			if (!goalStep.Text.Equals(instruction.Text)) return true;
			if (goalStep.LineNumber != prevStep.LineNumber) return true;

			return false;
		}

		private (string content, Dictionary<string, string> injections) HandleInjections(string content, bool isSetup)
		{
			var regex = new Regex(@"^@([a-z0-9]+)\s*=(.*)$", RegexOptions.IgnoreCase | RegexOptions.Multiline);
			var matches = regex.Matches(content);
			var injections = new Dictionary<string, string>();
			foreach (Match match in matches)
			{
				var injectName = match.Groups[1].Value.Trim();
				var injectType = match.Groups[2].Value.Trim();

				((ServiceContainer)container).RegisterForPLangUserInjections(injectName, injectType, isSetup);
				content = content.Replace(match.Value, "");

				injections.Add(injectName, injectType);
			}
			return (content.Trim(), injections);
		}


		public string GetBuildPathOfGoalFile(string goalFilePath, string rootPath, string rootBuildPath)
		{
			var path = goalFilePath.Replace(".goal", "").WithoutRoot(rootPath);
			if (path.StartsWith(Path.DirectorySeparatorChar)) path = path.Substring(1);
			return Path.Join(rootBuildPath, path);
		}

		public List<App> GetApps(bool includeOs = true)
		{
			var appFolders = fileSystem.Directory.Exists("/apps") ? fileSystem.Directory.GetDirectories("/apps") : [];


			List<App> apps = new();

			foreach (var folder in appFolders)
			{
				apps.Add(LoadApp(folder));
			}

			if (!includeOs) return apps;

			var osPath = fileSystem.Path.Join(fileSystem.SystemDirectory, "/apps");
			var osAppFolders = fileSystem.Directory.Exists(osPath) ? fileSystem.Directory.GetDirectories(osPath) : [];

			foreach (var folder in osAppFolders)
			{
				apps.Add(LoadApp(folder));
			}


			return apps;
		}

		private App LoadApp(string folder)
		{
			var app = new BuilderApp(fileSystem);
			app.Name = folder.Replace(Path.Join(fileSystem.RootDirectory, "apps"), "").TrimStart(Path.DirectorySeparatorChar);
			app.RelativePath = folder.WithoutRoot(fileSystem.RootDirectory);
			app.AbsolutePath = folder;

			var files = fileSystem.Directory.GetFiles(folder, "*.goal", SearchOption.AllDirectories);
			foreach (var file in files)
			{
				if (IsInHiddenFolder(file, app.AbsolutePath)) continue;

				var fileRelativePath = file.Replace(app.AbsolutePath, "");
				if (fileRelativePath.Contains(Path.DirectorySeparatorChar + "apps")) continue;


				app.Goals.AddRange(ParseGoalFile(file));
			}


			return app;
		}

		public List<Goal> GetGoalFilesToBuild(bool force = false)
		{
			var goals = GetGoals(force);
			var goalsToBuild = goals.Where(p => !p.IsEvent);

			var orderedFiles = goalsToBuild
				.OrderBy(goal => !goal.RelativeGoalFolderPath.Equals(Path.DirectorySeparatorChar.ToString()))
				.ThenBy(goal => goal.RelativeGoalPath)
				.ThenBy(goal => goal.Visibility != Visibility.Public)
				.ToList();


			return orderedFiles;

		}
		
	}

}
