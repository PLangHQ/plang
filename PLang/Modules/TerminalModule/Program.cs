using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using PLang.Attributes;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Interfaces;
using PLang.Models;
using PLang.Runtime;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PLang.Modules.TerminalModule
{
	[Description("Terminal/Console access to run external applications")]
	[Effect(Effects.Opaque)]
	public class Program : BaseProgram
	{
		private readonly ILogger logger;
		private readonly IPLangFileSystem fileSystem;
		private readonly IEngine engine;
		private readonly IPseudoRuntime pseudoRuntime;
		public const string ProcessKeepAliveKind = "Process";
		public Program(ILogger logger, IPLangFileSystem fileSystem, IEngine engine, IPseudoRuntime pseudoRuntime) : base()
		{
			this.logger = logger;
			this.fileSystem = fileSystem;
			this.engine = engine;
			this.pseudoRuntime = pseudoRuntime;
		}

		// Run and Start are the two verbs of one process, as `terminal X` and `start terminal X`: the same start, the same
		// value, and the difference in the name, where the builder cannot forget it as it forgot a flag.
		[Description(@"Run a program, wait until it has ended, and return it, so the step writes it to a %variable%: %t.output% is what it wrote to standard output, %t.error% to standard error, %t.exitcode% its exit code.
The step fails when the exit code is not 0 (or one of the parse template's ok codes); output on standard error with exit code 0 is not a failure.
Arguments are handed to the program as they are; no shell reads them. For a step that starts a program and goes on while it runs (`start terminal ...`) use Start.")]
		[Example("terminal git status, write to %git%", @"appExecutableName=""git"", parameters=[""status""], ReturnValues = %git%")]
		[Example("terminal /usr/bin/du, parameters: [%dir%] working dir: \"/srv\", write to %usage%", @"appExecutableName=""/usr/bin/du"", parameters=[""%dir%""], pathToWorkingDirInTerminal=""/srv"", ReturnValues = %usage%")]
		[Example("terminal sudo -S apt update, input %password%, environment {\"DEBIAN_FRONTEND\": \"noninteractive\"}, write to %apt%", @"appExecutableName=""sudo"", parameters=[""-S"",""apt"",""update""], input=""%password%"", environment={""DEBIAN_FRONTEND"":""noninteractive""}, ReturnValues = %apt%")]
		[Example("terminal df, parameters: [\"-P\"], parse with \"/parsers/df.json\", write to %disks%", @"appExecutableName=""df"", parameters=[""-P""], parseWith=""/parsers/df.json"", ReturnValues = %disks%")]
		public async Task<(PlangProcess?, IError?, Properties?)> Run(
			[Description("The program to run, e.g. git in `terminal git status`, or a full path such as /usr/bin/ffmpeg")] string appExecutableName,
			[Description("The arguments handed to the program, one entry each, in the order the step writes them")] List<string>? parameters = null,
			[Description("The directory the program runs in, stated by the step as e.g. `working dir: \"/srv/app\"`")] string? pathToWorkingDirInTerminal = null,
			[Description("Text written to the program's standard input, which is then closed, e.g. `input %password%`. It is not on the command line, so it is not seen in the list of processes")] string? input = null,
			[Description("Environment variables for the program, e.g. `environment {\"LANG\": \"C\"}`, added to the app's own. A null value removes that variable")] Dictionary<string, object?>? environment = null,
			[Description("The goal called for each line on standard output while it runs, `on output line call X`, with %line% and %process%. A line handed to a goal is not kept in %t.output%")] GoalToCallInfo? onOutputLine = null,
			[Description("The goal called for each line on standard error while it runs, `on error line call X`, with %line% and %process%. A line handed to a goal is not kept in %t.error%")] GoalToCallInfo? onErrorLine = null,
			[Description("true when the step says the terminal window should not be shown, e.g. `hide terminal`. false otherwise")] bool hideTerminal = false,
			[Description("Path to a JSON template file that turns the program's text output into objects, stated by the step as e.g. `parse with \"/parsers/df.json\"`; %t.output% is then the parsed value. Null when the step does not say parse with")] string? parseWith = null)
		{
			var lines = GoalLines(onOutputLine, onErrorLine, null);
			return await RunProcess(appExecutableName, parameters, pathToWorkingDirInTerminal, input, environment, hideTerminal, parseWith, null, lines, Lifetime.UntilExit);
		}

		[Description(@"Start a program and go on while it runs, e.g. `start terminal claude -p, write to %bot%`. It returns the process at once: write to its standard input with `write out %text% to %bot%`, end it with `stop process %bot%`, read %bot.output%, %bot.error% and, once it has ended, %bot.exitcode%.
It is stopped when the goal that started it ends, unless the step hands its lines to goals (on output line, on error line, on exit): then it runs beside the app until it is stopped or the app ends.
For a step that waits for the program and uses what it wrote (`terminal ...`) use Run.")]
		[Example("start terminal /bin/cat, write to %cat%", @"appExecutableName=""/bin/cat"", ReturnValues = %cat%")]
		[Example("start terminal \"claude\", parameters [\"-p\"], on output line call OnLine, on exit call OnExit, write to %bot%", @"appExecutableName=""claude"", parameters=[""-p""], onOutputLine={Name=""OnLine""}, onExit={Name=""OnExit""}, ReturnValues = %bot%")]
		public async Task<(PlangProcess?, IError?, Properties?)> Start(
			[Description("The program to run, e.g. claude, or a full path such as /usr/bin/node")] string appExecutableName,
			[Description("The arguments handed to the program, one entry each, in the order the step writes them")] List<string>? parameters = null,
			[Description("The directory the program runs in, stated by the step as e.g. `working dir: \"/srv/app\"`")] string? pathToWorkingDirInTerminal = null,
			[Description("Text written to the program's standard input, which is then closed, e.g. `input %data%`. Without it standard input stays open for `write out ... to %t%`")] string? input = null,
			[Description("Environment variables for the program, e.g. `environment {\"LANG\": \"C\"}`, added to the app's own. A null value removes that variable")] Dictionary<string, object?>? environment = null,
			[Description("The goal called for each line on standard output, `on output line call X`, with %line% and %process%. A line handed to a goal is not kept in %t.output%")] GoalToCallInfo? onOutputLine = null,
			[Description("The goal called for each line on standard error, `on error line call X`, with %line% and %process%. A line handed to a goal is not kept in %t.error%")] GoalToCallInfo? onErrorLine = null,
			[Description("The goal called when the program has ended, `on exit call X`, with %exitCode% and %process%")] GoalToCallInfo? onExit = null,
			[Description("true when the step says the terminal window should not be shown, e.g. `hide terminal`. false otherwise")] bool hideTerminal = false,
			[Description("A name for the process, shown in runtime stats; the program name when the step gives none")] string? name = null)
		{
			bool handedToGoals = onOutputLine != null || onErrorLine != null || onExit != null;
			var lines = GoalLines(onOutputLine, onErrorLine, onExit);
			return await RunProcess(appExecutableName, parameters, pathToWorkingDirInTerminal, input, environment, hideTerminal, null, name, lines,
				handedToGoals ? Lifetime.BesideApp : Lifetime.UntilGoalEnds);
		}

		private LineHandlers GoalLines(GoalToCallInfo? onOutputLine, GoalToCallInfo? onErrorLine, GoalToCallInfo? onExit)
		{
			return new LineHandlers(
				onOutputLine == null ? null : (process, line) => CallGoal(onOutputLine, process, "line", line),
				onErrorLine == null ? null : (process, line) => CallGoal(onErrorLine, process, "line", line),
				onExit == null ? null : (process, exitCode) => CallGoal(onExit, process, "exitCode", exitCode));
		}

		[Description("End a program started with `start terminal`, e.g. `stop process %bot%`. Its onExit goal is called.")]
		[Example("stop process %bot%", @"process=""%bot%""")]
		public async Task<IError?> StopProcess(object process)
		{
			if (process is not PlangProcess plangProcess)
			{
				return new ProgramError($"{process ?? "null"} is not a process started with `start terminal`", goalStep, function);
			}
			plangProcess.Stop();
			await Task.WhenAny(plangProcess.Completion, Task.Delay(5000));
			return null;
		}

		// RunTerminal, RunTerminalStreaming and StartProcess are what steps built before Run were built as. They are
		// hidden from the builder and keep what those steps got: RunTerminal the output itself, not the process.

		[LlmIgnore]
		public async Task<(object?, IError?, Properties?)> RunTerminal(
			string appExecutableName,
			List<string>? parameters = null,
			string? pathToWorkingDirInTerminal = null,
			[HandlesVariable] string? variableNameForDeltaOnStandardStream = null,
			[HandlesVariable] string? variableNameForDeltaOnErrorStream = null,
			bool hideTerminal = false,
			string? parseWith = null)
		{
			var (parser, parserError) = LoadParser(parseWith);
			if (parserError != null) return (null, parserError, null);

			var session = parser?.NewSession();
			var lines = new LineHandlers(null, null, null);
			if (!string.IsNullOrEmpty(variableNameForDeltaOnStandardStream))
			{
				lines = lines with
				{
					Output = (process, line) =>
					{
						process.AddOutput(line);
						var delta = parser == null ? line : parser.ParseStreamLine(line, session!);
						if (delta != null) memoryStack.Put(variableNameForDeltaOnStandardStream, delta, goalStep: goalStep);
						return Task.CompletedTask;
					}
				};
			}
			if (!string.IsNullOrEmpty(variableNameForDeltaOnErrorStream))
			{
				lines = lines with
				{
					Error = (process, line) =>
					{
						process.AddError(line);
						memoryStack.Put(variableNameForDeltaOnErrorStream, line, goalStep: goalStep);
						return Task.CompletedTask;
					}
				};
			}

			var lifetime = goalStep.WaitForExecution ? Lifetime.UntilExit : Lifetime.BesideApp;
			// Empty input: standard input is closed at once, also when the step does not wait.
			var (plangProcess, error, properties) = await RunProcess(appExecutableName, parameters, pathToWorkingDirInTerminal, "", null, hideTerminal, parseWith, null, lines, lifetime);
			return (plangProcess?.Output, error, properties);
		}

		[LlmIgnore]
		public async Task<(object?, IError?, Properties?)> RunTerminalStreaming(
			string appExecutableName,
			[HandlesVariable] string variableNameForDeltaOnStandardStream,
			List<string>? parameters = null,
			string? pathToWorkingDirInTerminal = null,
			[HandlesVariable] string? variableNameForDeltaOnErrorStream = null,
			bool hideTerminal = false,
			string? parseWith = null)
		{
			return await RunTerminal(appExecutableName, parameters, pathToWorkingDirInTerminal,
				variableNameForDeltaOnStandardStream, variableNameForDeltaOnErrorStream, hideTerminal, parseWith);
		}

		[LlmIgnore]
		public async Task<(PlangProcess?, IError?)> StartProcess(
			string appExecutableName,
			List<string>? parameters = null,
			string? pathToWorkingDirInTerminal = null,
			GoalToCallInfo? onOutputLine = null,
			GoalToCallInfo? onErrorLine = null,
			GoalToCallInfo? onExit = null,
			string? name = null)
		{
			// A process started this way kept running beside the app whether or not it had goals for its lines.
			var lines = new LineHandlers(
				onOutputLine == null ? (_, _) => Task.CompletedTask : (process, line) => CallGoal(onOutputLine, process, "line", line),
				onErrorLine == null ? (_, _) => Task.CompletedTask : (process, line) => CallGoal(onErrorLine, process, "line", line),
				onExit == null ? null : (process, exitCode) => CallGoal(onExit, process, "exitCode", exitCode));
			var (plangProcess, error, _) = await RunProcess(appExecutableName, parameters, pathToWorkingDirInTerminal, null, null, false, null, name, lines, Lifetime.BesideApp);
			return (plangProcess, error);
		}

		/// <summary>How long a process lives: until it exits (the step waits), until the goal that started it ends, or
		/// beside the app until it is stopped or the app ends.</summary>
		private enum Lifetime { UntilExit, UntilGoalEnds, BesideApp }

		/// <summary>Where each line and the exit go. A stream with no handler keeps its lines in %t.output% / %t.error%.</summary>
		private record LineHandlers(Func<PlangProcess, string, Task>? Output, Func<PlangProcess, string, Task>? Error, Func<PlangProcess, int, Task>? Exit);

		private async Task<(PlangProcess?, IError?, Properties?)> RunProcess(string appExecutableName, List<string>? parameters,
			string? pathToWorkingDirInTerminal, string? input, Dictionary<string, object?>? environment, bool hideTerminal,
			string? parseWith, string? name, LineHandlers lines, Lifetime lifetime)
		{
			var (parser, parserError) = LoadParser(parseWith);
			if (parserError != null) return (null, parserError, null);

			var startInfo = new ProcessStartInfo
			{
				FileName = ResolveExecutable(appExecutableName),
				WorkingDirectory = ResolveWorkingDir(pathToWorkingDirInTerminal),
				CreateNoWindow = hideTerminal,
			};
			// An argument is text: a number or a boolean (`plang exec Y port=8091 restart=true`) is written as text, a boolean in lower case
			foreach (var parameter in parameters ?? []) if (parameter != null) startInfo.ArgumentList.Add(parameter);
			foreach (var (key, value) in environment ?? [])
			{
				if (value == null) startInfo.Environment.Remove(key);
				else startInfo.Environment[key] = value is bool b ? b.ToString().ToLowerInvariant() : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
			}

			var process = new PlangProcess(startInfo, name ?? appExecutableName);

			// With the parse template's stderr "output", standard error is part of the output, in the order lines arrive
			// across the two streams (not the order the program wrote them).
			var stderrMode = parser?.Stderr ?? TerminalParser.StderrMode.Error;
			Func<string, Task> onOutput = lines.Output == null ? line => { process.AddOutput(line); return Task.CompletedTask; } : line => lines.Output(process, line);
			Func<string, Task> onError = lines.Error != null ? line => lines.Error(process, line)
				: stderrMode == TerminalParser.StderrMode.Output ? line => { process.AddError(line); process.AddOutput(line); return Task.CompletedTask; }
				: line => { process.AddError(line); return Task.CompletedTask; };

			try
			{
				process.Start(onOutput, onError, lines.Exit == null ? null : exitCode => lines.Exit(process, exitCode));
			}
			catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
			{
				return (null, new ProgramError($"Could not start {appExecutableName}: {ex.Message}", goalStep, function, Exception: ex), null);
			}

			// The program reads standard input until it is closed. A step that waits, or gives input, closes it; a
			// program the step only starts keeps it open for `write out ... to %t%`.
			if (input != null || lifetime == Lifetime.UntilExit) await process.CloseInput(input);

			if (lifetime != Lifetime.UntilExit)
			{
				var root = RootEngine();
				root.KeepAliveRegistry.Add(ProcessKeepAliveKind, process.Name, process);
				_ = process.Completion.ContinueWith(_ => root.KeepAliveRegistry.Remove(process, ProcessKeepAliveKind, dispose: false), TaskScheduler.Default);
				if (lifetime == Lifetime.UntilGoalEnds) context.CallStack.AddDisposable(process.CloseAtGoalEnd());
				return (process, null, null);
			}

			await process.Completion;

			var properties = new Properties();
			properties.Add(new ObjectValue("ExitCode", process.ExitCode));
			if (parser != null)
			{
				var parsed = parser.ParseAll((string)process.Output!);
				process.SetParsedOutput(parsed.Value);
				properties.Add(new ObjectValue("Unmatched", new JArray(parsed.Unmatched)));
			}

			// The step is an error when, and only when, the exit code is not ok: 0, or the codes of the parser. Output on stderr with
			// an ok exit code is not an error (many programs write progress and warnings there), and a non-zero exit code always is,
			// whether or not the program wrote to stderr.
			var okExitCodes = parser?.OkExitCodes ?? new[] { 0 };
			IError? error = null;
			if (!okExitCodes.Contains(process.ExitCode!.Value))
			{
				error = new ProgramError($"Command: {string.Join(" ", startInfo.ArgumentList)}\nExit code {process.ExitCode}, expected one of [{string.Join(", ", okExitCodes)}]\n{process.ErrorTail(5)}", goalStep, function);
			}
			return (process, error, properties);
		}

		private (TerminalParser? Parser, IError? Error) LoadParser(string? parseWith)
		{
			if (string.IsNullOrWhiteSpace(parseWith)) return (null, null);

			var templatePath = GetPath(parseWith);
			if (!fileSystem.File.Exists(templatePath))
			{
				return (null, new ProgramError($"Parse template not found: {parseWith}. Looked for {templatePath}", goalStep, function));
			}
			var (parser, parserError) = TerminalParser.Create(fileSystem.File.ReadAllText(templatePath), parseWith);
			if (parser == null) return (null, new ProgramError(parserError!, goalStep, function));
			return (parser, null);
		}

		private IEngine RootEngine()
		{
			var root = engine;
			while (root.ParentEngine != null) root = root.ParentEngine;
			return root;
		}

		// The goals run as the app's own, each call on a context of its own: not on the context of the step that started
		// the process, which may be a request that ended long ago, and not shared between the output and the error
		// stream, whose goals run at the same time.
		private async Task CallGoal(GoalToCallInfo goalToCall, PlangProcess process, string variableName, object value)
		{
			var root = RootEngine();
			var callingGoal = goal;
			var processContext = new PLangContext(MemoryStack.New(root.Container, root), root, ExecutionMode.Console);
			processContext.CallingStep = goalStep;
			processContext.CallStack.EnterGoal(callingGoal);
			contextAccessor.Current = processContext;
			var call = new GoalToCallInfo(goalToCall.Name, new Dictionary<string, object?>(goalToCall.Parameters ?? new())) { Path = goalToCall.Path };
			call.Parameters[variableName] = value;
			call.Parameters["process"] = process;
			using var origin = RunOrigin.App();
			var (_, task, error) = await pseudoRuntime.RunGoal(root, contextAccessor, fileSystem.RelativeAppPath, call, callingGoal, waitForExecution: false);
			if (error != null)
			{
				logger.LogError($"{goalToCall.Name} for process {process.Name}: {error.Message}");
				return;
			}
			if (task is Task running) await running;
		}

		private string ResolveWorkingDir(string? pathToWorkingDirInTerminal)
		{
			if (!string.IsNullOrWhiteSpace(pathToWorkingDirInTerminal)) return GetPath(pathToWorkingDirInTerminal);
			if (Goal != null && Goal.IsSystem && context.CallingStep != null) return context.CallingStep.Goal.AbsoluteGoalFolderPath;
			return (Goal != null) ? Goal.AbsoluteGoalFolderPath : fileSystem.GoalsPath;
		}

		private string ResolveExecutable(string appExecutableName)
		{
			if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && string.IsNullOrEmpty(Path.GetExtension(appExecutableName)))
			{
				appExecutableName = appExecutableName + ".exe";
			}
			var fileNameWithPath = GetPath(appExecutableName);
			if (fileSystem.File.Exists(fileNameWithPath)) return fileNameWithPath;
			fileNameWithPath = GetPath(Path.Join("/bin", appExecutableName));
			if (fileSystem.File.Exists(fileNameWithPath)) return fileNameWithPath;
			// not found as a file, so it must be on PATH
			return appExecutableName;
		}
	}
}
