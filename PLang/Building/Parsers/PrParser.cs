using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json.Linq;
using PLang.Building.Model;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Exceptions;
using PLang.Interfaces;
using PLang.Models;
using PLang.Runtime;
using PLang.SafeFileSystem;
using PLang.Utils;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using UglyToad.PdfPig.DocumentLayoutAnalysis.Export;
using static PLang.Runtime.Startup.ModuleLoader;
using static PLang.Utils.VariableHelper;

namespace PLang.Building.Parsers
{
	public class PrParser
	{
		private IReadOnlyList<Goal> goals = null!;
		private IReadOnlyList<Goal> publicGoals = null!;
		private IReadOnlyList<Goal> systemGoals = null!;
		private IReadOnlyList<Goal> runtimeEventsGoals = null!;
		private IReadOnlyList<Goal> builderEventsGoals = null!;

		ConcurrentDictionary<string, List<Goal>> Events = new();
		ConcurrentDictionary<string, List<Goal>> SystemEvents = new();
		// One PrParser is shared by the root engine and every engine it rents out, so requests
		// read and fill this cache at the same time.
		private readonly ConcurrentDictionary<string, Instruction> instructions = new();
		private readonly IPLangFileSystem fileSystem;
		private readonly ILogger logger;
		private bool disposed;

		public PrParser(IPLangFileSystem fileSystem, ILogger logger)
		{
			this.fileSystem = fileSystem;
			this.logger = logger;

			goals = GetGoals();
			systemGoals = GetSystemGoals();
			
			builderEventsGoals = GetEventsFiles(true);
			runtimeEventsGoals = GetEventsFiles(false);

		}

		public Goal? GetEvent(string name)
		{
			var events = GetEvents(name);
			return events.FirstOrDefault();
		}
		public List<Goal> GetEvents(string name)
		{
			if (Events.TryGetValue(name, out var eventGoals)) return eventGoals;

			eventGoals = new();
			if (goals == null) return eventGoals;
			eventGoals = goals.Where(p => p.GoalName.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
			Events.TryAdd(name, eventGoals);
			return eventGoals;
		}

		public Goal? GetSystemEvent(string name)
		{
			var events = GetSystemEvents(name);
			return events.FirstOrDefault();
		}
		public List<Goal> GetSystemEvents(string name)
		{
			if (SystemEvents.TryGetValue(name, out var eventGoals)) return eventGoals;

			eventGoals = new();
			if (goals == null) return eventGoals;
			eventGoals = systemGoals.Where(p => p.GoalName.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
			SystemEvents.TryAdd(name, eventGoals);
			return eventGoals;
		}

		/// <summary>
		/// Whether a path sits inside a directory, comparing path segments and not raw text.
		///
		/// StartsWith on its own reads "/x/plang-ref/..." as being inside "/x/plang", because
		/// "plang-ref" begins with "plang". That made every system goal look like an app goal
		/// whenever the app folder name was a text prefix of the runtime folder name, so the
		/// system goal's .pr was then looked for under the app and never found.
		/// </summary>
		private bool IsInside(string path, string directory)
		{
			if (string.IsNullOrEmpty(directory)) return false;

			var separator = fileSystem.Path.DirectorySeparatorChar;
			var dir = directory.TrimEnd(separator) + separator;
			return path.StartsWith(dir, StringComparison.Ordinal);
		}

		public virtual Goal? ParsePrFile(string absolutePrFilePath)
		{
			if (!absolutePrFilePath.Contains(".pr"))
			{
				throw new ArgumentException($"path ({absolutePrFilePath} does not contain .pr file");
			}

			var goal = JsonHelper.ParseFilePath<Goal>(fileSystem, absolutePrFilePath);
			if (goal == null)
			{
				return null;
			}
			Prepare(goal, absolutePrFilePath);
			if (goal.IsSystem) goal.SystemLayer = SystemLayers.Runtime;
			return goal;
		}

		// Fills in the paths of a goal read from a .pr file, from where the file lies
		private void Prepare(Goal goal, string absolutePrFilePath)
		{
			var appAbsoluteStartupPath = fileSystem.RootDirectory;
			if (!IsInside(absolutePrFilePath, fileSystem.RootDirectory) || PathHelper.IsPlangInstallation(absolutePrFilePath, fileSystem))
			{
				appAbsoluteStartupPath = absolutePrFilePath.Substring(0, absolutePrFilePath.IndexOf(".build"));
			}


			var appsPath = absolutePrFilePath.WithoutRoot(appAbsoluteStartupPath);
			if (appsPath.StartsWith(fileSystem.Path.DirectorySeparatorChar + "apps" + fileSystem.Path.DirectorySeparatorChar))
			{
				var paths = appsPath.Split(fileSystem.Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
				appsPath = fileSystem.Path.DirectorySeparatorChar + paths[0] + fileSystem.Path.DirectorySeparatorChar + paths[1];
				goal.AppName = paths[1];

				goal.RelativeAppStartupFolderPath = appsPath;
				goal.RelativeGoalFolderPath = fileSystem.Path.TrimEndingDirectorySeparator(fileSystem.Path.Join(appsPath, goal.RelativeGoalFolderPath));
				goal.RelativeGoalPath = fileSystem.Path.TrimEndingDirectorySeparator(fileSystem.Path.Join(appsPath, goal.RelativeGoalPath));
				goal.RelativePrPath = fileSystem.Path.TrimEndingDirectorySeparator(fileSystem.Path.Join(appsPath, goal.RelativePrPath));
				goal.RelativePrFolderPath = fileSystem.Path.TrimEndingDirectorySeparator(fileSystem.Path.Join(appsPath, goal.RelativePrFolderPath));
				goal.AbsoluteAppStartupFolderPath = fileSystem.Path.TrimEndingDirectorySeparator(fileSystem.Path.GetFullPath(fileSystem.Path.Join(appAbsoluteStartupPath, appsPath)));

			}
			else if (appsPath.StartsWith(fileSystem.Path.DirectorySeparatorChar + ".services" + fileSystem.Path.DirectorySeparatorChar))
			{
				int i = 0;
				var paths = appsPath.Split(fileSystem.Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
				appsPath = fileSystem.Path.DirectorySeparatorChar + paths[0] + fileSystem.Path.DirectorySeparatorChar + paths[1];
				goal.AppName = paths[1];

				goal.RelativeAppStartupFolderPath = appsPath;
				goal.RelativeGoalFolderPath = fileSystem.Path.TrimEndingDirectorySeparator(fileSystem.Path.Join(appsPath, goal.RelativeGoalFolderPath));
				goal.RelativeGoalPath = fileSystem.Path.TrimEndingDirectorySeparator(fileSystem.Path.Join(appsPath, goal.RelativeGoalPath));
				goal.RelativePrPath = fileSystem.Path.TrimEndingDirectorySeparator(fileSystem.Path.Join(appsPath, goal.RelativePrPath));
				goal.RelativePrFolderPath = fileSystem.Path.TrimEndingDirectorySeparator(fileSystem.Path.Join(appsPath, goal.RelativePrFolderPath));
				goal.AbsoluteAppStartupFolderPath = fileSystem.Path.TrimEndingDirectorySeparator(fileSystem.Path.GetFullPath(fileSystem.Path.Join(appAbsoluteStartupPath, appsPath)));
			}
			else
			{
				goal.AppName = fileSystem.Path.DirectorySeparatorChar.ToString();

				goal.AbsoluteAppStartupFolderPath = fileSystem.Path.GetFullPath(appAbsoluteStartupPath);
				goal.RelativeAppStartupFolderPath = fileSystem.Path.DirectorySeparatorChar.ToString();
			}


			goal.AbsoluteGoalPath = fileSystem.Path.GetFullPath(fileSystem.Path.Join(appAbsoluteStartupPath, goal.RelativeGoalPath));
			goal.AbsoluteGoalFolderPath = fileSystem.Path.GetFullPath(fileSystem.Path.Join(appAbsoluteStartupPath, goal.RelativeGoalFolderPath));
			goal.AbsolutePrFilePath = fileSystem.Path.GetFullPath(fileSystem.Path.Join(appAbsoluteStartupPath, goal.RelativePrPath));
			goal.AbsolutePrFolderPath = fileSystem.Path.GetFullPath(fileSystem.Path.Join(appAbsoluteStartupPath, goal.RelativePrFolderPath));

			AdjustPathsToOS(goal);
			goal.IsSystem = IsInside(absolutePrFilePath, fileSystem.SystemDirectory);

			/* save memory */
			goal.Description = null;
			if (goal.BuilderVersion != null)
			{
				goal.BuilderVersion = string.IsInterned(goal.BuilderVersion) ?? string.Intern(goal.BuilderVersion);
			}


			for (int i = 0; i < goal.GoalSteps.Count; i++)
			{
				goal.GoalSteps[i].AbsolutePrFilePath = fileSystem.Path.GetFullPath(fileSystem.Path.Join(goal.AbsolutePrFolderPath, goal.GoalSteps[i].PrFileName).AdjustPathToOs());
				goal.GoalSteps[i].RelativePrPath = fileSystem.Path.Join(goal.RelativePrFolderPath, goal.GoalSteps[i].PrFileName).AdjustPathToOs();
				goal.GoalSteps[i].AppStartupPath = appAbsoluteStartupPath.AdjustPathToOs();
				goal.GoalSteps[i].Number = i;
				goal.GoalSteps[i].Index = i;
				

				//remove from memory uneeded data for runtime
				goal.GoalSteps[i].Goal = goal;
				goal.GoalSteps[i].LlmRequest = null;
				goal.GoalSteps[i].PrFile = null;
				goal.GoalSteps[i].Description = null;
				goal.GoalSteps[i].UserIntent = null;
				goal.GoalSteps[i].Confidence = null;

				// testing to reduce memory of repeated strings
				if (goal.GoalSteps[i].ModuleType != null)
				{
					goal.GoalSteps[i].ModuleType = string.IsInterned(goal.GoalSteps[i].ModuleType) ?? string.Intern(goal.GoalSteps[i].ModuleType);
				}
				if (goal.GoalSteps[i].BuilderVersion != null)
				{
					goal.GoalSteps[i].BuilderVersion = string.IsInterned(goal.GoalSteps[i].BuilderVersion) ?? string.Intern(goal.GoalSteps[i].BuilderVersion);
				}
				if (goal.GoalSteps[i].PrFileName != null)
				{
					goal.GoalSteps[i].PrFileName = string.IsInterned(goal.GoalSteps[i].PrFileName) ?? string.Intern(goal.GoalSteps[i].PrFileName);
				}
			}

		}

		protected virtual void ThrowIfDisposed()
		{
			if (this.disposed)
			{
				throw new ObjectDisposedException(this.GetType().FullName);
			}
		}

		private static void AdjustPathsToOS(Goal goal)
		{
			goal.RelativeAppStartupFolderPath = goal.RelativeAppStartupFolderPath.AdjustPathToOs();
			goal.RelativeGoalFolderPath = goal.RelativeGoalFolderPath.AdjustPathToOs();
			goal.RelativeGoalPath = goal.RelativeGoalPath.AdjustPathToOs();
			goal.RelativePrPath = goal.RelativePrPath.AdjustPathToOs();
			goal.RelativePrFolderPath = goal.RelativePrFolderPath.AdjustPathToOs();

			goal.AbsoluteAppStartupFolderPath = goal.AbsoluteAppStartupFolderPath.AdjustPathToOs();
			goal.AbsoluteGoalPath = goal.AbsoluteGoalPath.AdjustPathToOs();
			goal.AbsoluteGoalFolderPath = goal.AbsoluteGoalFolderPath.AdjustPathToOs();
			goal.AbsolutePrFilePath = goal.AbsolutePrFilePath.AdjustPathToOs();
			goal.AbsolutePrFolderPath = goal.AbsolutePrFolderPath.AdjustPathToOs();
		}

		// The cache is keyed by path, and a deploy can put another build of a step at the same path, so a cached instruction
		// for another module than the step is read again from disk. When the file on disk is for another module too, the
		// instruction wins: its function was built for its module, so the step runs on that module. This happens when the
		// builder wrote one module in 00. Goal.pr and another in the step file (e.g. 'set debug mode = false' listed as
		// VariableModule with an EnvironmentModule.RemoveDebugMode instruction).
		public Instruction? ParseInstructionFile(GoalStep step)
		{
			if (instructions.TryGetValue(step.AbsolutePrFilePath, out var instruction) && IsForStep(instruction, step))
			{
				return instruction;
			}

			var layer = step.Goal?.SystemLayer;
			var layerFileSystem = layer > 0 && layer != SystemLayers.Runtime ? GetLayers().First(p => p.Layer == layer).FileSystem : fileSystem;
			instruction = JsonHelper.ParseFilePath<Instruction>(layerFileSystem, step.AbsolutePrFilePath);
			if (instruction == null) return null;

			instruction.LlmRequest = null;
			if (!IsForStep(instruction, step))
			{
				logger.LogWarning("{PrFile} is built for {InstructionModule} but its goal lists the step '{StepText}' as {StepModule}; the step runs on {InstructionModule}. Rebuild the goal to make them agree",
					step.AbsolutePrFilePath, instruction.ModuleType, step.Text, step.ModuleType, instruction.ModuleType);
				step.ModuleType = instruction.ModuleType;
			}
			instructions[step.AbsolutePrFilePath] = instruction;

			return instruction;
		}

		// Older .pr files have no ModuleType on the instruction; those cannot be checked and are taken as they are.
		private static bool IsForStep(Instruction instruction, GoalStep step)
		{
			if (string.IsNullOrEmpty(instruction.ModuleType) || string.IsNullOrEmpty(step.ModuleType)) return true;
			return string.Equals(instruction.ModuleType, step.ModuleType, StringComparison.Ordinal);
		}
		public IReadOnlyList<Goal> ForceLoadAllGoals()
		{
			var goals = LoadAllGoals(true);
			return goals;
		}
		/*
		public async Task<List<Goal>> GoalFromGoalsFolder(string appName, IFileAccessHandler fileAccessHandler)
		{
			var path = AppContext.BaseDirectory;
			await fileAccessHandler.ValidatePathResponse(appName, path, "y", fileSystem.Id);
			// not using IPlangFileSystem here, we need to get the goal in the runtime folder
			var files = fileSystem.Directory.GetFiles(fileSystem.Path.Join(path, "Goals", ".build"), ISettings.GoalFileName, SearchOption.AllDirectories).ToList();

			var goals = new List<Goal>();
			foreach (var file in files)
			{
				var goal = ParsePrFile(file);
				if (goal != null)
				{
					if (this.goals.FirstOrDefault(p => p.RelativePrPath == goal.RelativePrPath) == null)
					{
						this.goals.Add(goal);
					}
					if (goal.Visibility == Visibility.Public && publicGoals.FirstOrDefault(p => p.RelativePrPath == goal.RelativePrPath) == null)
					{
						publicGoals.Add(goal);
					}
				}
			}

			return this.goals;
		}*/

		public IReadOnlyList<Goal> LoadAllGoals(bool force = false)
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			logger.LogDebug($"   -- Loading all goals(force:{force})");

			// Cleared before the new goals are handed out as well as after, so a step of the new goals cannot be
			// given an instruction that was cached from the previous build.
			if (force) instructions.Clear();
			GetGoals(force);
			GetSystemGoals(force);

			if (force)
			{
				instructions.Clear();
				// The name lookups hold Goal objects from the previous load. Engines used to get
				// a fresh PrParser, so a stale entry lived only as long as that engine; now that
				// the parser is shared it would outlive every reload.
				Events.Clear();
				SystemEvents.Clear();

				// Same for the events files: an engine created after a rebuild used to parse them
				// again, with one parser they are reloaded here, before EventRuntime.Reload reads them.
				builderEventsGoals = LoadEventsFiles(true);
				runtimeEventsGoals = LoadEventsFiles(false);
			}

			logger.LogDebug($"   -- Done loading all goals - {stopwatch.ElapsedMilliseconds}");
			return goals;
		}

		public List<Goal> LoadAllGoalsByPath(string dir)
		{

			string buildDir = fileSystem.Path.Join(dir, ".build");
			if (!fileSystem.Directory.Exists(buildDir))
			{
				return new List<Goal>();
			}

			var files = fileSystem.Directory.GetFiles(buildDir, ISettings.GoalFileName, SearchOption.AllDirectories).ToList();
			files = files.Select(file => new
			{
				FileName = file,
				Order = file.ToLower().EndsWith(@"events\events\00. goal.pr") ? 0 :
					file.ToLower().Contains(@"events\") ? 1 :
					file.ToLower().Contains(@"setup\") ? 2 :
					file.ToLower().Contains(@"start\") ? 3 : 4
			}).OrderBy(file => file.Order)
				.ThenBy(file => file.FileName)
				.Select(file => file.FileName).ToList();


			var goals = new List<Goal>();
			foreach (var file in files)
			{
				var goal = ParsePrFile(file);
				if (goal != null)
				{
					goals.Add(goal);
				}
			}

			return goals;
		}

		public List<Goal> LoadAppsByPath(string dir)
		{

			string appsDir = fileSystem.Path.Join(dir, "apps");
			List<string> files = new();
			if (fileSystem.Directory.Exists(appsDir))
			{
				var unsortedFiles = fileSystem.Directory.GetFiles(appsDir, ISettings.GoalFileName, SearchOption.AllDirectories).ToList();
				unsortedFiles = unsortedFiles.Select(file => new
				{
					FileName = file,
					Order = file.ToLower().EndsWith(@"events\events\00. goal.pr") ? 0 :
					file.ToLower().Contains(@"events\") ? 1 :
					file.ToLower().Contains(@"setup\") ? 2 :
					file.ToLower().Contains(@"start\") ? 3 : 4
				})
					.OrderBy(file => file.Order)
					.ThenBy(file => file.FileName)
					.Select(file => file.FileName).ToList();
				files.AddRange(unsortedFiles);
			}

			var goals = new List<Goal>();
			foreach (var file in files)
			{
				var goal = ParsePrFile(file);
				if (goal != null)
				{
					goals.Add(goal);
				}
			}
			return goals;
		}
		public IReadOnlyList<Goal> GetAllGoals()
		{
			if (goals.Count > 0) return goals;

			LoadAllGoals();
			return goals;
		}

		public IReadOnlyList<Goal> GetPublicGoals()
		{
			if (publicGoals.Count > 0) return publicGoals;
			LoadAllGoals();
			return publicGoals;
		}

		public (Goal? Goal, IError? Error) GetGoal(GoalToCallInfo goalToCall)
		{
			var goals = GetAllGoals();
			if (!string.IsNullOrEmpty(goalToCall.Path))
			{
				string path = goalToCall.Path.AdjustPathToOs();
				var goal = goals.FirstOrDefault(p => p.RelativePrPath.Equals(path));
				if (goal == null)
				{
					var systemGoals = GetSystemGoals();
					goal = systemGoals.FirstOrDefault(p => p.RelativePrPath.Equals(path));
					if (goal == null)
					{
						string somePath = "";
						goal = goals.FirstOrDefault(p => p.GoalName == "MockAurPurchase");
						if (goal != null)
						{
							somePath = goal.RelativePrPath;
						}

						return (null, new NotFoundError($"Goal {goalToCall.Name} could not be found. Search at {path} => {somePath}", "GoalNotFound"));
					}
				}
				return (goal, null);
			}

			// `on start call /routes/Main` is built with the name and no path; a name with a folder is found the way
			// `call goal /routes/Main` finds it, from the app's root. It was compared to goal names and never found.
			if (goalToCall.Name.Contains('/') || goalToCall.Name.Contains('\\'))
			{
				var (byPath, _) = GoalHelper.GetGoal("/", fileSystem.RootDirectory, goalToCall, goals, GetSystemGoals());
				if (byPath != null) return (byPath, null);
			}

			var goalsFound = goals.Where(p => p.GoalName.Equals(goalToCall.Name, StringComparison.OrdinalIgnoreCase));
			if (goalsFound.Count() > 1)
			{
				string fixSuggestion = $"Rename one of these goals:\n\t{string.Join("\n", goalsFound.Select(p => p.RelativeGoalPath))}";
				return (null, new Error($"Found more the one goal with the name {goalToCall.Name}. Cannot decide which to use.",
					FixSuggestion: fixSuggestion));
			}
			if (goalsFound.Any())
			{
				return (goalsFound.First(), null);
			}
			return (null, new NotFoundError($"Goal {goalToCall.Name} could not be found.", "GoalNotFound"));
		}

		public Goal? GetGoal(string absolutePrFilePath)
		{
			return ParsePrFile(absolutePrFilePath);
		}

		public Goal? GetGoalByAppAndGoalName(string appStartupPath, string goalNameOrPath, Goal? callingGoal = null)
		{
			if (string.IsNullOrEmpty(appStartupPath))
			{
				throw new ArgumentNullException(nameof(appStartupPath));
			}
			if (string.IsNullOrEmpty(goalNameOrPath))
			{
				throw new ArgumentNullException(nameof(goalNameOrPath));
			}
			/*
			 * ProcessVideo - goal belonging to same appStartupPath, located in any folder, root first, then by alphabetical order of folders
			 * ui/List - in ui folder, 
			 * apps/HelloWorld - finds a goal located in apps named HelloWorld
			 * apps/Ffmpeg/Convert - maps to apps/Ffmpeg/Convert.goal
			 * if you want to use app, path must start with apps/
			 */
			appStartupPath = appStartupPath.AdjustPathToOs();
			if (appStartupPath == fileSystem.Path.DirectorySeparatorChar.ToString())
			{
				appStartupPath = fileSystem.RootDirectory;
			}
			goalNameOrPath = goalNameOrPath.AdjustPathToOs().Replace(".goal", "").Replace("!", "");

			if (appStartupPath != fileSystem.RootDirectory && !fileSystem.IsPlangRooted(appStartupPath))
			{
				appStartupPath = appStartupPath.TrimEnd(fileSystem.Path.DirectorySeparatorChar);
				if (!appStartupPath.StartsWith(fileSystem.Path.DirectorySeparatorChar.ToString()))
				{
					appStartupPath = fileSystem.Path.DirectorySeparatorChar.ToString() + appStartupPath;
				}
			}

			// The result depends only on the normalized name, the calling goal's folder and the loaded goal list,
			// so it is remembered per (name, folder) until the list is replaced by a reload. Scanning all goals
			// with several string comparisons per goal was a measurable part of every `call goal`.
			// A miss (null) is remembered too; an ambiguous name throws and is therefore not remembered.
			var loaded = goals;
			var cache = lookupCache;
			if (cache == null || !ReferenceEquals(cache.LoadedFrom, loaded))
			{
				cache = new GoalLookupCache(loaded);
				lookupCache = cache;
			}
			var cacheKey = (goalNameOrPath, callingGoal?.RelativeGoalFolderPath);
			if (cache.Found.TryGetValue(cacheKey, out var cachedGoal)) return cachedGoal;

			var found = FindGoalByName(appStartupPath, goalNameOrPath, callingGoal);
			cache.Found[cacheKey] = found;
			return found;
		}

		private sealed class GoalLookupCache
		{
			public GoalLookupCache(IReadOnlyList<Goal> loadedFrom) { LoadedFrom = loadedFrom; }
			public IReadOnlyList<Goal> LoadedFrom { get; }
			public ConcurrentDictionary<(string, string?), Goal?> Found { get; } = new();
		}
		private volatile GoalLookupCache? lookupCache;

		/// <summary>Entry counts of the goal lists and caches this parser holds, by name, for runtime diagnostics.</summary>
		public Dictionary<string, int> GetCacheCounts()
		{
			return new Dictionary<string, int>
			{
				["pr_parser_goals"] = goals?.Count ?? 0,
				["pr_parser_system_goals"] = systemGoals?.Count ?? 0,
				["pr_parser_instructions"] = instructions.Count,
				["pr_parser_goal_lookup"] = lookupCache?.Found.Count ?? 0,
				["pr_parser_events"] = Events.Count,
				["pr_parser_system_events"] = SystemEvents.Count,
			};
		}

		private Goal? FindGoalByName(string appStartupPath, string goalNameOrPath, Goal? callingGoal)
		{
			Goal? goal = null;

			// first check for goal inside same goal file as the calling goal
			if (callingGoal != null && !goalNameOrPath.Contains(fileSystem.Path.DirectorySeparatorChar))
			{
				goal = goals.FirstOrDefault(p => p.RelativeGoalFolderPath == callingGoal.RelativeGoalFolderPath && p.GoalName.Equals(goalNameOrPath, StringComparison.OrdinalIgnoreCase));
				if (goal != null) return goal;
			}

			// match goal from root, e.g. /Start
			if (goalNameOrPath.StartsWith(fileSystem.Path.DirectorySeparatorChar))
			{
				goal = goals.FirstOrDefault(p => p.RelativePrFolderPath.Equals(fileSystem.Path.Join(".build", goalNameOrPath), StringComparison.OrdinalIgnoreCase));
				if (goal != null) return goal;
			}

			// match goal from calling goal, e.g. calling goal is in /ui/ folder, when goalNameOrPath is user/edit, it matches /ui/user/edit.goal
			if (callingGoal != null && !goalNameOrPath.StartsWith(fileSystem.Path.DirectorySeparatorChar))
			{
				var newGoalPath = fileSystem.Path.Join(".build", callingGoal.RelativeGoalFolderPath, goalNameOrPath);
				goal = goals.FirstOrDefault(p => p.RelativePrFolderPath.Equals(newGoalPath, StringComparison.OrdinalIgnoreCase));
				if (goal != null) return goal;
			}

			goal = goals.FirstOrDefault(p => p.RelativePrFolderPath.Equals(fileSystem.Path.Join(".build", goalNameOrPath), StringComparison.OrdinalIgnoreCase));
			if (goal != null) return goal;

			goal = goals.FirstOrDefault(p => goalNameOrPath.TrimStart(fileSystem.Path.DirectorySeparatorChar).Equals(fileSystem.Path.Join(p.RelativeGoalFolderPath, p.GoalName).TrimStart(fileSystem.Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase));
			if (goal != null) return goal;


			var possibleGoals = goals.Where(p => p.RelativePrFolderPath.EndsWith(goalNameOrPath, StringComparison.OrdinalIgnoreCase)).ToList();
			if (possibleGoals.Count == 1) return possibleGoals[0];
			if (possibleGoals.Count > 1)
			{
				var goalNames = possibleGoals.Select(p =>
				{
					return p.RelativeGoalPath;
				});
				throw new GoalNotFoundException($"{goalNameOrPath} Could not be found. There are {possibleGoals.Count} to choose from. {string.Join(",", goalNames)}", appStartupPath, goalNameOrPath);
			}

			return goal;
		}

		public IReadOnlyList<Goal> GetGoals(bool force = false)
		{
			if (!force && goals != null) return goals;

			goals = LoadAllGoalsByPath(fileSystem.RootDirectory);
			publicGoals = goals.Where(p => p.Visibility == Visibility.Public).ToList();


			return goals;
		}

		public IReadOnlyList<Goal> GetSystemGoals(bool force = false)
		{
			if (!force && systemGoals != null) return systemGoals;

			// The system goals are the runtime's, replaced by those of the same folder and name in the system folder of the
			// app, or else of an app above it
			var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			var merged = new List<Goal>();
			foreach (var layer in GetLayers())
			{
				merged.AddRange(LoadLayerGoals(layer, "").Where(p => found.Add(Key(p))));
			}
			merged.AddRange(LoadAllGoalsByPath(fileSystem.SystemDirectory).Where(p => found.Add(Key(p))));
			systemGoals = merged;

			return systemGoals;

			static string Key(Goal goal) => goal.RelativeGoalFolderPath + "|" + goal.GoalName;
		}

		private record SystemLayerFolder(int Layer, string Root, IPLangFileSystem FileSystem);
		private List<SystemLayerFolder>? layers;

		// The system folders in front of the runtime's: the app's own (0), then those of the apps above it (1 and up)
		private List<SystemLayerFolder> GetLayers()
		{
			if (layers != null) return layers;

			var list = new List<SystemLayerFolder>();
			var roots = new[] { fileSystem.RootDirectory }.Concat(fileSystem.ParentAppRoots).ToList();
			for (int i = 0; i < roots.Count; i++)
			{
				var system = fileSystem.Path.GetFullPath(fileSystem.Path.Join(roots[i], "system"));
				if (!string.IsNullOrEmpty(fileSystem.SystemDirectory) && system.Equals(fileSystem.Path.GetFullPath(fileSystem.SystemDirectory), StringComparison.OrdinalIgnoreCase)) continue;
				if (i > 0 && (!SystemLayers.HasBuiltSystem(roots[i]) || roots[i].Equals(fileSystem.RootDirectory, StringComparison.OrdinalIgnoreCase))) continue;

				// A folder above the app is read through a file system of its own: the runtime reads its goals, and the
				// app's steps get no access to it
				list.Add(new SystemLayerFolder(i, roots[i], i == 0 ? fileSystem : new PLangFileSystem(roots[i], fileSystem.Path.DirectorySeparatorChar.ToString())));
			}
			return layers = list;
		}

		// The goals under .build/system/<folder> of a layer, with paths as the runtime's own system goals have them
		private List<Goal> LoadLayerGoals(SystemLayerFolder layer, string folder)
		{
			var goals = new List<Goal>();
			var buildDir = fileSystem.Path.Join(layer.Root, ".build", "system", folder);
			if (!layer.FileSystem.Directory.Exists(buildDir)) return goals;

			foreach (var file in layer.FileSystem.Directory.GetFiles(buildDir, ISettings.GoalFileName, SearchOption.AllDirectories).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
			{
				var goal = ParseLayerGoal(layer, file);
				if (goal != null) goals.Add(goal);
			}
			return goals;
		}

		private Goal? ParseLayerGoal(SystemLayerFolder layer, string file)
		{
			var goal = JsonHelper.ParseFilePath<Goal>(layer.FileSystem, file);
			if (goal == null) return null;

			Prepare(goal, file);
			// A goal of an app, it has no rights of the runtime's system goals
			goal.IsSystem = false;
			goal.SystemLayer = layer.Layer;

			var separator = fileSystem.Path.DirectorySeparatorChar;
			var appRoot = fileSystem.Path.GetFullPath(layer.Root);
			goal.AbsoluteAppStartupFolderPath = fileSystem.Path.Join(appRoot, "system");
			goal.RelativeGoalFolderPath = WithoutSystem(goal.RelativeGoalFolderPath);
			goal.RelativeGoalPath = WithoutSystem(goal.RelativeGoalPath);
			goal.RelativePrPath = WithoutSystem(goal.RelativePrPath);
			goal.RelativePrFolderPath = WithoutSystem(goal.RelativePrFolderPath);
			foreach (var step in goal.GoalSteps)
			{
				step.RelativePrPath = WithoutSystem(step.RelativePrPath);
				step.AppStartupPath = goal.AbsoluteAppStartupFolderPath;
			}
			return goal;

			// "/system/events" is "/events", ".build/system/events" is ".build/events"
			string WithoutSystem(string path)
			{
				var parts = path.Split(separator).ToList();
				var index = parts.FindIndex(p => p.Equals("system", StringComparison.OrdinalIgnoreCase));
				if (index != -1) parts.RemoveAt(index);
				var result = string.Join(separator, parts);
				return result.Length == 0 ? separator.ToString() : result;
			}
		}
		public List<Goal> GetApps()
		{
			var groupedGoals = GetAllGoals().GroupBy(p => p.AppName);
			var goals = new List<Goal>();
			foreach (var groupedGoal in groupedGoals)
			{
				var goal = groupedGoal.FirstOrDefault();
				if (goal != null && goal.RelativeAppStartupFolderPath.StartsWith(fileSystem.Path.DirectorySeparatorChar + "apps"))
				{
					goals.Add(goal);
				}
			}
			return goals;
		}

		public async Task<(List<Goal>? Goals, IError? Error)> LoadAppPath(string appName, IFileAccessHandler fileAccessHandler)
		{
			var path = fileSystem.GoalsPath;
			var appPath = fileSystem.Path.Join(path, appName, ".build");

			List<string>? files = new();

			if (fileSystem.Directory.Exists(appPath))
			{
				files = fileSystem.Directory.GetFiles(fileSystem.Path.Join(appPath, ".build"), ISettings.GoalFileName, SearchOption.AllDirectories).ToList();
			}

			if (files.Count == 0)
			{
				appPath = fileSystem.Path.Join(fileSystem.SystemDirectory, appName, ".build");
				if (fileSystem.Directory.Exists(appPath))
				{
					files = fileSystem.Directory.GetFiles(appPath, ISettings.GoalFileName, SearchOption.AllDirectories).ToList();
				}
			}
			var goals = new List<Goal>();
			foreach (var file in files)
			{
				var goal = ParsePrFile(file);
				if (goal != null)
				{
					goals.Add(goal);
				}
			}
			if (goals.Count == 0) return (null, new Error($"App '{appName}' could not be found", "AppNotFound"));
			return (goals, null);
		}


		public (List<Instruction>? Instructions, IError? Error) GetInstructions(IReadOnlyList<GoalStep> steps, string? functionName = null)
		{
			var instructions = new List<Instruction>();
			foreach (var step in steps)
			{
				var instruction = ParseInstructionFile(step);
				if (instruction == null) continue;

				if (instruction.Function.Name != functionName) continue;

				instructions.Add(instruction);
			}

			return (instructions, null);

		}

		public IReadOnlyList<Goal> GetEventsFiles(bool builder = false)
		{
			if (builderEventsGoals != null && builder) return builderEventsGoals;
			if (runtimeEventsGoals != null && !builder) return runtimeEventsGoals;

			return LoadEventsFiles(builder);
		}

		private IReadOnlyList<Goal> LoadEventsFiles(bool builder)
		{
			// An app built for the first time has no .build folder yet; the system's events still apply to it.
			List<Goal> eventFiles = new();
			string eventsName = (!builder) ? GoalHelper.RuntimeEventsName : GoalHelper.BuilderEventsName;

			AddEventFiles(eventFiles, fileSystem.BuildPath, eventsName);

			// Then those of the system folders in front of the runtime's, the app's own first
			foreach (var layer in GetLayers())
			{
				AddLayerEventFiles(eventFiles, layer, eventsName);
			}

			// The system folder built as an app has the system's events as its own; they are loaded once.
			var systemBuildPath = fileSystem.Path.Join(fileSystem.SystemDirectory, ".build");
			if (fileSystem.Path.GetFullPath(fileSystem.BuildPath).TrimEnd('/', '\\') == fileSystem.Path.GetFullPath(systemBuildPath).TrimEnd('/', '\\')) return eventFiles;

			AddEventFiles(eventFiles, systemBuildPath, eventsName);

			return eventFiles;

		}

		private void AddLayerEventFiles(List<Goal> eventFiles, SystemLayerFolder layer, string eventsName)
		{
			var folder = fileSystem.Path.Join("events", eventsName);
			var buildFolder = fileSystem.Path.Join(layer.Root, ".build", "system", folder);
			var rootEventFilePath = fileSystem.Path.Join(buildFolder, "00. Goal.pr");
			if (layer.FileSystem.File.Exists(rootEventFilePath))
			{
				var goal = ParseLayerGoal(layer, rootEventFilePath);
				if (goal != null) eventFiles.Add(goal);
			}

			if (!layer.FileSystem.Directory.Exists(buildFolder)) return;

			foreach (var goalFolder in layer.FileSystem.Directory.GetDirectories(buildFolder).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
			{
				var prFile = fileSystem.Path.Join(goalFolder, "00. Goal.pr");
				if (!layer.FileSystem.File.Exists(prFile)) continue;

				var goal = ParseLayerGoal(layer, prFile);
				if (goal != null && goal.GoalSteps.Any(p => p.EventBinding != null)) eventFiles.Add(goal);
			}
		}

		// The built events/<name>.goal, then the files of events/<name>/ in name order. Both build into
		// .build/events/<name>/, where a folder is also a sub goal of <name>.goal; only the folder's files are events.
		private void AddEventFiles(List<Goal> eventFiles, string buildPath, string eventsName)
		{
			var folder = fileSystem.Path.Join(buildPath, "events", eventsName);

			var rootEventFilePath = fileSystem.Path.Join(folder, "00. Goal.pr");
			if (fileSystem.File.Exists(rootEventFilePath))
			{
				var goal = this.ParsePrFile(rootEventFilePath);
				if (goal != null) eventFiles.Add(goal);
			}

			if (!fileSystem.Directory.Exists(folder)) return;

			foreach (var goalFolder in fileSystem.Directory.GetDirectories(folder).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
			{
				var prFile = fileSystem.Path.Join(goalFolder, "00. Goal.pr");
				if (!fileSystem.File.Exists(prFile)) continue;

				var goal = this.ParsePrFile(prFile);
				if (goal != null && GoalHelper.IsInEventFolder(goal, eventsName)) eventFiles.Add(goal);
			}
		}
		
	}
}
