using LightInject;
using NBitcoin.Secp256k1;
using Newtonsoft.Json;
using PLang.Building;
using PLang.Building.Model;
using PLang.Building.Parsers;
using PLang.Container;
using PLang.Errors;
using PLang.Errors.Handlers;
using PLang.Interfaces;
using PLang.Models;
using PLang.Modules;
using PLang.Resources;
using PLang.Runtime;
using PLang.SafeFileSystem;
using PLang.Utils;
using System.IO.Abstractions;
using System.IO.Compression;
using System.Reflection;
using static PLang.Executor;

namespace PLang
{
	public class Executor
	{
		private readonly IServiceContainer container;
		private readonly PrParser prParser;
		private readonly IPLangFileSystem fileSystem;
		private readonly IErrorHandler errorHandler;
		private IEngine engine;

		private IBuilder builder;

		private static IFileSystemWatcher? watcher = null;

		public Executor(IServiceContainer container)
		{
			this.container = container;

			this.prParser = container.GetInstance<PrParser>();
			this.fileSystem = container.GetInstance<IPLangFileSystem>();

		}

		public enum ExecuteType
		{
			Runtime = 0,
			Builder = 1
		}

		public async static Task<(IEngine Engine, object? Variables, IError? Error)> RunGoal(string goalName, Dictionary<string, object?>? parameters = null)
		{
			throw new NotImplementedException("This needs to be fixed, RunGoal needs to take in context. Since only one method calls this, maybe delete this method?");
			/*
			AppContext.SetSwitch("InternalGoalRun", true);
			AppContext.SetSwitch("Runtime", true);
			using (var container = new ServiceContainer())
			{
				container.RegisterForPLangConsole(Environment.CurrentDirectory, System.IO.Path.DirectorySeparatorChar.ToString());
				
				var engine = container.GetInstance<IEngine>();
				engine.Init(container, nu);

				var context = new PLangContext(container.GetInstance<MemoryStack>(), engine);

				if (parameters != null)
				{
					foreach (var param in parameters)
					{
						engine.GetMemoryStack().Put(param.Key, param.Value);
					}
				}
				var prParser = container.GetInstance<PrParser>();
				var fileAccessHandler = container.GetInstance<IFileAccessHandler>();
				var fileSystem = container.GetInstance<IPLangFileSystem>();

				await prParser.GoalFromGoalsFolder(fileSystem.RootDirectory, fileAccessHandler);

				var allGoals = prParser.GetAllGoals();
				var goal = allGoals.FirstOrDefault(p => p.RelativeGoalPath.Equals(goalName.AdjustPathToOs(), StringComparison.OrdinalIgnoreCase));
				if (goal == null) return (engine, null, new Error($"Goal {goalName} could not be found"));

				var (vars, error) = await engine.RunGoal(goal, context);
				AppContext.SetSwitch("InternalGoalRun", false);
				return (engine, vars, error);
			}*/
		}

		

		public async Task<(object? Variables, IError? Error)> Execute(string[] args, ExecuteType executeType)
		{
			var version = args.FirstOrDefault(p => p == "--version") != null;
			if (version)
			{
				var assembly = Assembly.GetAssembly(this.GetType());

				Console.WriteLine("plang version: " + assembly.GetName().Version.ToString());
				return (null, null);
			}

			if (args.Length > 0 && args[0] == "p")
			{
				if (executeType == ExecuteType.Runtime)
				{
					var result2 = await Run2(args[1..]);
					return (result2.Variables, result2.Error);
				} else if (executeType == ExecuteType.Builder)
				{
					var buildResult = await Build2(args[1..]);
					return (buildResult.Variables, buildResult.Error);
				}
					
			}

			var debug = args.FirstOrDefault(p => p == "--debug") != null;
			var validate = args.FirstOrDefault(p => p == "--validate") != null;
			var test = args.FirstOrDefault(p => p == "--test") != null;
			var watch = args.FirstOrDefault(p => p == "--watch") != null;

			LoadParametersToAppContext(args);
			if (args.FirstOrDefault(p => p == "exec") != null)
			{
				var list = args.ToList();
				list.Remove("exec");
				args = list.ToArray();
			}

			AppContext.SetSwitch("Builder", (executeType == ExecuteType.Builder));
			AppContext.SetSwitch("Runtime", (executeType == ExecuteType.Runtime));
			AppContext.SetSwitch("Validate", validate);

			if (executeType == ExecuteType.Builder)
			{
				AppContext.SetSwitch(ReservedKeywords.DetailedError, true);
				var buildError = await Build(args);
				if (watch)
				{
					WatchFolder(fileSystem.GoalsPath, "*.goal");
					Console.Read();
				}
				// Was `return (null, null)` - the build errors were discarded here, so the console
				// exited 0 on a failed build and CI or a deploy script had no way to notice.
				return (null, buildError);
			}

			if (watch)
			{
				WatchFolder(fileSystem.GoalsPath, "*.goal");
			}
			
			var result = await Run(debug, test, args);
			return (result.Variables, result.Error);

		}

		private void LoadParametersToAppContext(string[] args)
		{
			var loggerLovel = args.FirstOrDefault(p => p.StartsWith("--logger"));
			if (loggerLovel != null)
			{
				AppContext.SetData("--logger", loggerLovel.Replace("--logger=", ""));
			}
			var llmerror = args.FirstOrDefault(p => p.ToLower().StartsWith("--llmerror"));
			if (llmerror != null)
			{
				AppContext.SetSwitch("llmerror", true);
			}
			var sharedPath = args.FirstOrDefault(p => p.ToLower().StartsWith("--sharedpath"));
			if (sharedPath != null)
			{
				var value = sharedPath.Contains('=') ? sharedPath[(sharedPath.IndexOf('=') + 1)..].Trim('"') : "";
				if (string.IsNullOrEmpty(value))
				{
					throw new PLang.Exceptions.RuntimeException("--sharedpath needs a path, e.g. --sharedpath=/var/lib/plang");
				}
				AppContext.SetData("sharedPath", value);
				var fileAccessHandler = container.GetInstance<IFileAccessHandler>();
				fileAccessHandler.GiveAccess(Environment.CurrentDirectory, fileSystem.Path.Join(AppContext.BaseDirectory, "os"));
			}

			// This is only for development of plang as it is hardcoded to point to http://localhost:10000
			// It will overwrite the default PlangLLMService class to use the local url
			var llmurl = args.FirstOrDefault(p => p.ToLower().StartsWith("--localllm"));
			if (llmurl != null)
			{
				AppContext.SetSwitch("localllm", true);
			}


			AppContext.SetSwitch("skipCode", args.FirstOrDefault(p => p.ToLower() == "--skipcode") != null);

		}

		public void SetupDebug()
		{

			Console.WriteLine("-- Debug mode");
			AppContext.SetSwitch(ReservedKeywords.Debug, true);
			/*
			var eventsPath = fileSystem.Path.Join(fileSystem.GoalsPath, "events", "external", "plang", "runtime");

			if (fileSystem.Directory.Exists(eventsPath)) return;

			fileSystem.Directory.CreateDirectory(eventsPath);

			using (MemoryStream ms = new MemoryStream(InternalApps.Runtime))
			using (ZipArchive archive = new ZipArchive(ms))
			{
				archive.ExtractToDirectory(fileSystem.GoalsPath, true);
			}*/
			return;

		}


		private void WatchFolder(string path, string filter)
		{
			if (watcher == null)
			{
				watcher = fileSystem.FileSystemWatcher.New();
			}

			if (!fileSystem.Directory.Exists(path))
			{
				fileSystem.Directory.CreateDirectory(path);
			}

			watcher.Path = path;

			watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName;
			watcher.IncludeSubdirectories = true;
			// Only watch text files.
			watcher.Filter = filter;

			// Add event handlers.
			watcher.Changed += async (object sender, FileSystemEventArgs e) =>
			{
				using (var container = new ServiceContainer())
				{
					container.RegisterForPLangConsole(Environment.CurrentDirectory, Environment.CurrentDirectory);

					var pLanguage = new Executor(container);
					await pLanguage.Build(null);

					prParser.ForceLoadAllGoals();
				}
			};


			watcher.Renamed += async (object sender, RenamedEventArgs e) =>
			{
				using (var container = new ServiceContainer())
				{
					container.RegisterForPLangConsole(Environment.CurrentDirectory, Environment.CurrentDirectory);

					var pLanguage = new Executor(container);
					await pLanguage.Build(null);

					prParser.ForceLoadAllGoals();
				}
			}; ;

			// Begin watching.
			watcher.EnableRaisingEvents = true;

		}

		public async Task<IError?> Build(string[]? args)
		{

			PLangContext context = null;
			try
			{
				this.engine = container.GetInstance<IEngine>();

				var msa = container.GetInstance<IMemoryStackAccessor>();
				var memoryStack = MemoryStack.New(container, engine);
				msa.Current = memoryStack;

				context = new PLangContext(memoryStack, this.engine, ExecutionMode.Console);
				var ca = container.GetInstance<IPLangContextAccessor>();
				ca.Current = context;

				this.engine.Init(container);

				LoadArgsToMemoryStack(args, memoryStack);

				var (goalPaths, goalError) = GetGoalPathsToBuild(args);
				if (goalError != null) return goalError;

				this.builder = container.GetInstance<IBuilder>();
				if (AppContext.TryGetSwitch(ReservedKeywords.DryRun, out var dryRun) && dryRun)
				{
					// Exit code 1 when a build has something to build, so `plang build --dry-run` can gate a deploy.
					var toBuild = builder.DryRun(goalPaths);
					return toBuild.Count == 0 ? null : new Error($"Dry run: {toBuild.Count(p => p.Step != null)} steps in {toBuild.Select(p => p.Goal).Distinct().Count()} goals would be built.", Key: "BuildNeeded", StatusCode: 409);
				}
				var errors = await builder.Start(container, context, goalPaths, withSetupGoals: true);
				if (errors != null && errors.Count > 0)
				{
					foreach (var error in errors)
					{
						await this.engine.GetEventRuntime().AppErrorEvents(error);
					}

					// Handed back so the caller can exit non-zero. The events above only notify;
					// they do not tell the process that the build did not succeed.
					if (errors.Count == 1) return errors[0];

					var multiple = new MultipleError(errors[0], $"{errors.Count} steps did not build");
					for (int i = 1; i < errors.Count; i++) multiple.Add(errors[i]);
					return multiple;
				}

				prParser.LoadAllGoals(true);
			}
			catch (Exception ex)
			{
				var error = new ExceptionError(ex);

				await this.engine.GetEventRuntime().AppErrorEvents(error);
				return error;
			}
			return null;
		}
		public async Task<(IEngine? Engine, object? Variables, IError? Error)> Build2(string[] args)
		{
			var result = CommandLineParser.Parse(args);

			// parse args => dict<string, object>
			var goalInfo = new GoalToCallInfo("Build")
			{
				Parameters = result.parameters,
				Path = $".build{System.IO.Path.DirectorySeparatorChar}Build{System.IO.Path.DirectorySeparatorChar}00. Goal.pr"
			};
			return await Run2(goalInfo);
		}

		public async Task<(IEngine? Engine, object? Variables, IError? Error)> Run2(string[] args)
		{
			// parse args => dict<string, object>
			var result = CommandLineParser.Parse(args);
			var goalInfo = new GoalToCallInfo(result.goalName)
			{
				Parameters = result.parameters,
				Path = $".build{System.IO.Path.DirectorySeparatorChar}Run{System.IO.Path.DirectorySeparatorChar}00. Goal.pr"
			};

			return await Run2(goalInfo);
		}
		public async Task<(IEngine? Engine, object? Variables, IError? Error)> Run2(GoalToCallInfo goalInfo)
		{
			var engine = container.GetInstance<IEngine>();
			engine.Init(container);
			
			var prParser = container.GetInstance<PrParser>();
			var (goal, error) = prParser.GetGoal(goalInfo);
			if (error != null) return (null, null, error);

			var step = (goal!.GoalSteps.Count > 0) ? goal?.GoalSteps[0] : GetDefaultStep();
			
			if (step.Instruction == null)
			{
				step.Instruction = prParser.ParseInstructionFile(step!)!;
			}

			var msa = container.GetInstance<IMemoryStackAccessor>();
			var memoryStack = MemoryStack.New(container, engine);
			msa.Current = memoryStack;

			var context = new PLangContext(memoryStack, engine, ExecutionMode.Console);
			var contextAccessor = container.GetInstance<IPLangContextAccessor>();
			contextAccessor.Current = context;
			context.CallStack = new CallStack();

			var classInstance = container.GetInstance(typeof(Modules.CallGoalModule.Program)) as BaseProgram;
			classInstance.Init(container, goal, step, step.Instruction, contextAccessor);

			var task = classInstance.Run();
			await task;
			var result = task.Result;

			return (engine, result.ReturnValue, result.Error);
		}

		private GoalStep GetDefaultStep()
		{
			var goalStep = new GoalStep();
			goalStep.Name = "Run";
			goalStep.Instruction = GetDefaultInstruction(goalStep);
			return goalStep;
		}

		private Building.Model.Instruction GetDefaultInstruction(GoalStep goalStep)
		{
			return JsonConvert.DeserializeObject<Building.Model.Instruction>(@"""
{
  ""Text"": ""call goal %goalName% %parameters%"",
  ""ModuleType"": ""PLang.Modules.CallGoalModule"",
  ""GenericFunctionType"": ""PLang.Modules.BaseBuilder+GenericFunction"",
  ""Function"": {
    ""Reasoning"": ""The user wants to call a goal dynamically with a goal name and parameters provided as variables. The RunGoal function is designed to call goals with a specified name and parameters, matching the user's intent exactly."",
    ""Name"": ""RunGoal"",
    ""Parameters"": [
      {
        ""Type"": ""PLang.Models.GoalToCallInfo"",
        ""Name"": ""goalInfo"",
        ""Value"": {
          ""Name"": ""%goalName%"",
          ""Parameters"": ""%parameters%""
        }
      },
      {
        ""Type"": ""System.Boolean"",
        ""Name"": ""waitForExecution"",
        ""Value"": true
      },
      {
        ""Type"": ""System.Int32"",
        ""Name"": ""delayWhenNotWaitingInMilliseconds"",
        ""Value"": 50
      },
      {
        ""Type"": ""System.UInt32"",
        ""Name"": ""waitForXMillisecondsBeforeRunningGoal"",
        ""Value"": 0
      },
      {
        ""Type"": ""System.Boolean"",
        ""Name"": ""keepMemoryStackOnAsync"",
        ""Value"": false
      },
      {
        ""Type"": ""System.Boolean"",
        ""Name"": ""isolated"",
        ""Value"": false
      },
      {
        ""Type"": ""System.Boolean"",
        ""Name"": ""disableSystemGoals"",
        ""Value"": false
      },
      {
        ""Type"": ""System.Boolean"",
        ""Name"": ""isEvent"",
        ""Value"": false
      }
    ],
    ""ReturnValues"": null
  },
  ""Properties"": null,
  ""BuilderVersion"": ""0.1.18.1"",
  ""Hash"": null,
  ""SignedMessage"": null
}

""");
		}

		public async Task<(IEngine? Engine, object? Variables, IError? Error)> Run(bool debug = false, bool test = false, string[]? args = null)
		{
			if (test) AppContext.SetSwitch(ReservedKeywords.Test, true);

			this.engine = container.GetInstance<IEngine>();

			
			var msa = container.GetInstance<IMemoryStackAccessor>();
			var memoryStack = MemoryStack.New(container, engine);
			msa.Current = memoryStack;

			var context = new PLangContext(memoryStack, this.engine, ExecutionMode.Console);
			var contextAccessor = container.GetInstance<IPLangContextAccessor>();
			contextAccessor.Current = context;

			this.engine.Init(container);

			var goalToRun = LoadArgsToMemoryStack(args, memoryStack);

			(var vars, var error) = await engine.Run(goalToRun, context);
			return (engine, vars, error);
		}

		// --goal=<path> makes the build targeted: only that goal file, or every goal file under that
		// folder, is built and the setup loop is skipped. The path is relative to the project root,
		// which is the working directory the build starts in, so "--goal=tests/Demo.goal" and
		// "--goal=/tests" both work. Without the flag the whole app is built as before.
		private (List<string>? Paths, IError? Error) GetGoalPathsToBuild(string[]? args)
		{
			var arg = args?.FirstOrDefault(p => p.StartsWith("--goal=", StringComparison.OrdinalIgnoreCase));
			if (arg == null) return (null, null);

			var relative = arg.Substring("--goal=".Length).Trim().Trim('"').TrimStart('/', '\\');
			if (string.IsNullOrEmpty(relative))
			{
				return (null, new Error("--goal needs a path, e.g. --goal=Start.goal or --goal=admin", Key: "MissingGoalPath"));
			}

			var absolute = fileSystem.Path.GetFullPath(fileSystem.Path.Join(fileSystem.RootDirectory, relative));
			if (fileSystem.File.Exists(absolute))
			{
				return ([absolute], null);
			}
			if (fileSystem.Directory.Exists(absolute))
			{
				var files = fileSystem.Directory.GetFiles(absolute, "*.goal", SearchOption.AllDirectories).ToList();
				if (files.Count == 0)
				{
					return (null, new Error($"No .goal files found under '{relative}' (looked in {absolute})", Key: "NoGoalFiles"));
				}
				return (files, null);
			}
			return (null, new Error($"--goal={relative} is neither a file nor a folder in the project root {fileSystem.RootDirectory}", Key: "GoalPathNotFound"));
		}

		private string LoadArgsToMemoryStack(string[]? args, MemoryStack memoryStack)
		{
			string goalToRun = "Start.goal";
			for (int i = 0; args != null && i < args.Length; i++)
			{
				if (args[i].StartsWith("--")) continue;
				if (args[i].Contains("="))
				{
					var value = args[i].Split('=', 2)[1];
					bool quoted = value.Length >= 2 && value.StartsWith("\"") && value.EndsWith("\"");
					if (value.StartsWith("\"")) value = value.Substring(1).Trim();
					if (value.EndsWith("\"")) value = value.Substring(0, value.Length - 1).Trim();

					object valueAsType = quoted ? value : GetValueAsType(value);

					memoryStack.Put(args[i].Split('=')[0].Trim(), valueAsType);
				}
				else if (args[i].ToLower() != "run" && !string.IsNullOrEmpty(args[i]))
				{
					goalToRun = args[i].Trim();
				}
			}
			return goalToRun;
		}

		// A value becomes a number only when the number writes back as the exact same text,
		// so 2e80405, 1e5, 0123 and 1,5 stay strings (hashes, zip codes, phone numbers).
		internal static object GetValueAsType(string value)
		{
			var invariant = System.Globalization.CultureInfo.InvariantCulture;
			if (int.TryParse(value, System.Globalization.NumberStyles.AllowLeadingSign, invariant, out int i)
				&& i.ToString(invariant) == value)
			{
				return i;
			}

			if (long.TryParse(value, System.Globalization.NumberStyles.AllowLeadingSign, invariant, out long l)
				&& l.ToString(invariant) == value)
			{
				return l;
			}
			if (double.TryParse(value, System.Globalization.NumberStyles.AllowLeadingSign | System.Globalization.NumberStyles.AllowDecimalPoint, invariant, out double d)
				&& double.IsFinite(d) && d.ToString(invariant) == value)
			{
				return d;
			}

			if (bool.TryParse(value, out bool b))
			{
				return b;
			}

			return value;
		}
	}

}