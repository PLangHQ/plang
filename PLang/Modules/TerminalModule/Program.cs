using LightInject;
using PLang.Utils;
using Microsoft.Extensions.Logging;
using PLang.Container;
using Newtonsoft.Json.Linq;
using PLang.Attributes;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Interfaces;
using PLang.Models;
using PLang.Runtime;
using PLang.Services.SigningService;
using Newtonsoft.Json;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PLang.Modules.TerminalModule
{
	[Description("Terminal/Console access to run external applications on this machine, and to stop them (`stop process %terminal%`). A plang app started with `start terminal plang ...` and the app that started it call each other's goals over standard input and output: `call goal X in %terminal%` (also `in %!app.name%` and `in parent`), and `start listening on stdio, on incoming call Allow` in the app that was started (only a step that says stdio; a `start listening` without it is another module). Not`tell %x% to Goal`, also when it has a parameter such as command: that asks another app, usually on another machine, to run its goal (the iroh module), and runs nothing here")]
	[Effect(Effects.Opaque)]
	public class Program : BaseProgram
	{
		private readonly ILogger logger;
		private readonly IPLangFileSystem fileSystem;
		private readonly IEngine engine;
		private readonly IPseudoRuntime pseudoRuntime;
		public const string ProcessKeepAliveKind = "Process";
		private readonly IPLangSigningService signingService;
		public Program(ILogger logger, IPLangFileSystem fileSystem, IEngine engine, IPseudoRuntime pseudoRuntime, IPLangSigningService signingService) : base()
		{
			this.signingService = signingService;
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
It is stopped when the goal that started it ends, unless that goal returns it (`return %bot%`): then the goal it is returned to owns it, and so on.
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
			[Description("A name for the process, shown in runtime stats; the program name when the step gives none")] string? name = null,
			[Description("When the program is a plang app that calls goals of this app (`call goal X in parent`): the goal that decides which goals it may call, `on incoming call Allow`. It gets %request% (%request.goal% and %request.parameters%) and throws an error to decline. Without it every call from the program is declined")] GoalToCallInfo? onIncoming = null)
		{
			var lines = GoalLines(onOutputLine, onErrorLine, onExit);
			return await RunProcess(appExecutableName, parameters, pathToWorkingDirInTerminal, input, environment, hideTerminal, null, name, lines, Lifetime.OwnedByGoal, onIncoming);
		}

		[Description("Call a goal in another plang app over the standard input and output of the process, and return what the goal returns. Any `call goal X in <variable>` or `call goal X in parent` is this, never the call goal module: the goal X is not in this app. `in %terminal%` is a plang app this app started with `start terminal plang ...`; `in parent` is the app that started this one. The other app takes the call with `start listening on stdio` (a child) or `on incoming call X` on `start terminal` (the parent). Calls run at the same time. Fails with ProcessEnded when the other app has ended and ProcessTimeout when it does not answer in time; the other app's own error comes back with its key and status")]
		[Example("call goal Update in %terminal%, version: \"2\", write to %result%", "goalName=\"Update\", process=\"%terminal%\", parameters={\"version\":\"2\"}, ReturnValues = %result%")]
		[Example("call goal Status in %!app.desk%, timeout 20 seconds, write to %status%", "goalName=\"Status\", process=\"%!app.desk%\", timeoutInSeconds=20, ReturnValues = %status%")]
		[Example("call goal Restart in parent, timeout 10 seconds", "goalName=\"Restart\", process=\"parent\", timeoutInSeconds=10")]
		public async Task<(object?, IError?)> CallGoalInProcess(string goalName, object process, Dictionary<string, object?>? parameters = null, int timeoutInSeconds = 60)
		{
			if (string.IsNullOrWhiteSpace(goalName)) return (null, new ProgramError("Say which goal the other app should run", goalStep, function));

			ProcessChannel? channel;
			if (process is PlangProcess plangProcess) channel = plangProcess.Channel;
			else if (process is string text && text.Trim().Equals("parent", StringComparison.OrdinalIgnoreCase))
			{
				channel = ParentState.ParentChannel;
				if (channel == null)
				{
					return (null, new ProgramError("This app does not listen on stdio, so it cannot call its parent", goalStep, function, Key: "NotListeningOnStdio",
						FixSuggestion: "Add `- start listening on stdio, on incoming call Allow` to the Start goal"));
				}
			}
			else return (null, new ProgramError($"{process ?? "null"} is not a process started with `start terminal`, and not `parent`", goalStep, function));

			return await channel.Call(goalName.Trim(), parameters, timeoutInSeconds, goalStep, function);
		}

		[Description("Take calls and messages from the app that started this one, over standard input and output. onIncoming: its `call goal X in %terminal%` runs goals of this app; the goal in onIncoming is called first with %request% (%request.goal% and %request.parameters%) and declines by throwing an error, otherwise the goal runs with the parameters and the answer is what it returns. onMessage: each line the other app writes with `write ... to %terminal%` calls that goal with %message%. This app can also call goals of the app that started it with `call goal X in parent`. Listening keeps the app running until the app that started it ends. One of onIncoming and onMessage is required")]
		[Example("start listening on stdio, on incoming call Allow", "onIncoming=\"Allow\"")]
		[Example("start listening on stdio, on message call Told", "onMessage=\"Told\"")]
		public async Task<IError?> ListenOnStdio(GoalToCallInfo? onIncoming = null, GoalToCallInfo? onMessage = null)
		{
			bool takesCalls = !string.IsNullOrEmpty(onIncoming?.Name);
			bool takesMessages = !string.IsNullOrEmpty(onMessage?.Name);
			if (!takesCalls && !takesMessages)
			{
				return new ProgramError("A goal that decides which goals may be called is required", goalStep, function,
					FixSuggestion: "Add 'on incoming call Allow' to the step, e.g. `- start listening on stdio, on incoming call Allow`. The goal gets %request% (%request.goal%, %request.parameters%) and throws an error to decline");
			}

			var channel = ParentState.ParentChannel ?? OpenParentChannel();
			// An app started with `run app` already takes the calls of the app that started it.
			if (takesCalls && !ParentState.IsChild) channel.OnRequest = Dispatcher(onIncoming!);
			if (takesMessages) TakeMessages(onMessage!);
			return null;
		}

		/// <summary>The state of the app this runs in: whether `run app` started it, and its conversation with the app on the other side.</summary>
		private RunByParentState ParentState => container.GetInstance<RunByParentState>();

		private ProcessChannel OpenParentChannel()
		{
			var state = ParentState;
			// An app that runs inside the app that started it talks to it directly.
			if (state.SendToParent != null)
			{
				var direct = new ProcessChannel(state.SendToParent) { TellsWhereItFailed = true };
				SignWithIdentity(direct);
				state.ParentChannel = direct;
				// The app lives until the app that started it stops it.
				KeepAlive(direct, StdioKeepAliveKind, "stdio");
				state.ChannelOpened.TrySetResult();
				return direct;
			}

			var output = Console.Out;
			var channel = new ProcessChannel(line => { lock (output) output.WriteLine(line); return Task.CompletedTask; }) { TellsWhereItFailed = true };
			SignWithIdentity(channel);
			state.ParentChannel = channel;

			KeepAlive(channel, StdioKeepAliveKind, "stdio");
			var input = Console.In;
			// Console reads block their thread, so the reader has one of its own.
			_ = Task.Factory.StartNew(async () =>
			{
				try
				{
					string? line;
					while ((line = await input.ReadLineAsync()) != null)
					{
						if (ProcessChannel.IsChannelLine(line)) await channel.Receive(line);
						else state.Messages.Writer.TryWrite(line);
					}
				}
				catch (IOException) { }
				finally
				{
					// The app that started this one has ended or closed its input.
					state.ParentChannel = null;
					channel.Dispose();
					RemoveKeepAlive(channel, StdioKeepAliveKind);
				}
			}, TaskCreationOptions.LongRunning);
			return channel;
		}

		// One goal takes the lines, one at a time and in the order they came.
		private void TakeMessages(GoalToCallInfo onMessage)
		{
			var state = ParentState;
			if (Interlocked.Exchange(ref state.TakingMessages, 1) == 1) return;

			var scope = ParentScope();
			_ = Task.Run(async () =>
			{
				await foreach (var line in state.Messages.Reader.ReadAllAsync())
				{
					IncomingCall.UseContext(scope.Engine, scope.ContextAccessor, scope.CallingGoal, scope.CallingStep);
					using var origin = RunOrigin.Parent(null);
					var parameters = new Dictionary<string, object?>(onMessage.Parameters ?? new()) { ["message"] = line };
					var (_, error) = await GoalCalls.Run(scope, onMessage.Name, parameters);
					if (error != null) logger.LogError($"{onMessage.Name} for a message from the app that started this one: {error.Message}");
				}
			});
		}

		private GoalCallScope ParentScope() => new(pseudoRuntime, IncomingCall.RootEngine(engine), contextAccessor, fileSystem.RootDirectory, goal, goalStep);

		/// <summary>
		/// What an app started with `run app` does before its goals run: the app that started it calls its goals, writes to
		/// it and answers its questions. Calls wait until the app has started.
		/// </summary>
		internal void ListenToParentApp()
		{
			var state = ParentState;
			if (Interlocked.Exchange(ref state.Listening, 1) == 1) return;

			var channel = state.ParentChannel ?? OpenParentChannel();
			var scope = ParentScope();
			channel.OnRequest = async request =>
			{
				await state.Started;
				IncomingCall.UseContext(scope.Engine, scope.ContextAccessor, scope.CallingGoal, scope.CallingStep);
				using var origin = RunOrigin.Parent(request.Identity);
				return await GoalCalls.Run(scope, request.Goal, request.Parameters);
			};
			engine.UserSink = new RunByParentSink(engine.UserSink, channel);
			engine.SystemSink = new RunByParentSink(engine.SystemSink, channel);
			context.UserSink = engine.UserSink;
			context.SystemSink = engine.SystemSink;
		}

		/// <summary>Starts the app in a folder as a process of its own, whose questions the goal onInput answers.</summary>
		internal async Task<(PlangProcess?, IError?)> StartApp(string folder, GoalToCallInfo? onInput)
		{
			var path = GetPath(folder);
			if (!fileSystem.Directory.Exists(fileSystem.Path.Join(path, ".build")))
			{
				return (null, new ProgramError($"No built app in {folder}: {path} has no .build folder", goalStep, function, Key: "AppNotFound", StatusCode: 404,
					FixSuggestion: $"Build the app first: `plang build` in {path}"));
			}

			var scope = ParentScope();
			PlangProcess? app = null;
			Func<ChannelRequest, Task<(object?, IError?)>> onRequest = async request =>
			{
				if (request.Goal != RunByParentState.InputGoal)
				{
					return (null, new ProgramError("Declined: an app started with `run app` asks questions, it does not call goals of this one", goalStep, function, StatusCode: 403));
				}
				if (string.IsNullOrEmpty(onInput?.Name))
				{
					return (null, new ProgramError("The app that started this one takes no questions. Add `on input call X` to its `run app` step", goalStep, function, Key: "CannotAsk", StatusCode: 403));
				}

				IncomingCall.UseContext(scope.Engine, scope.ContextAccessor, scope.CallingGoal, scope.CallingStep);
				using var origin = RunOrigin.App();
				var parameters = new Dictionary<string, object?>(onInput.Parameters ?? new());
				foreach (var (key, value) in request.Parameters) parameters[key] = value;
				parameters["app"] = app;
				return await GoalCalls.Run(scope, onInput.Name, parameters);
			};

			// The system folders of this app and of those above it apply to the started one
			var state = new RunByParentState(true) { ParentAppRoots = SystemLayers.ForChild(fileSystem) };
			ServiceContainer? appContainer = null;
			Task? running = null;
			// What `write ... to %app%` writes: a line of the conversation goes to the app's channel, once the app has opened it
			// (or ended before it did); any other line is a message the app's goal takes.
			Func<string, Task> writeToApp = async line =>
			{
				if (!ProcessChannel.IsChannelLine(line))
				{
					state.Messages.Writer.TryWrite(line);
					return;
				}
				await Task.WhenAny(state.ChannelOpened.Task, running ?? Task.CompletedTask);
				if (state.ParentChannel == null) throw new InvalidOperationException("The app has ended");
				await state.ParentChannel.Receive(line);
			};
			app = new PlangProcess(folder, writeToApp, () => StopApp(appContainer, state));
			state.SendToParent = line => ProcessChannel.IsChannelLine(line) ? app.Channel.Receive(line) : Task.CompletedTask;
			app.Channel.OnRequest = onRequest;
			SignWithIdentity(app.Channel);

			try
			{
				appContainer = new ServiceContainer();
				appContainer.RegisterInstance(state);
				appContainer.RegisterForPLangConsole(path, "/");
				var appEngine = appContainer.GetInstance<IEngine>();
				appEngine.Name = folder;
				var capture = new AppOutputCapture(app);
				appEngine.UserSink = capture;
				appEngine.SystemSink = capture;
				appContainer.GetInstance<PLang.SafeFileSystem.IFileAccessHandler>().GiveAccess(path, System.IO.Path.Join(AppContext.BaseDirectory, "os"));

				app.StartApp(() => RunAppEngine(appContainer, appEngine), null);
				running = app.Completion;
			}
			catch (Exception ex)
			{
				app.Dispose();
				return (null, new ProgramError($"Could not start the app in {folder}: {ex.Message}", goalStep, function, Exception: ex));
			}

			// The goal of this step owns the app, as it owns a program.
			context.CallStack.Own(app);
			var root = RootEngine();
			root.KeepAliveRegistry.Add(ProcessKeepAliveKind, app.Name, app);
			_ = app.Completion.ContinueWith(_ => root.KeepAliveRegistry.Remove(app, ProcessKeepAliveKind, dispose: false), TaskScheduler.Default);
			return (app, null);
		}

		/// <summary>Runs the app's Start goal. The app lives until nothing keeps it alive; the exit code is 1 when it ended on an error.</summary>
		private static async Task<int> RunAppEngine(ServiceContainer appContainer, IEngine appEngine)
		{
			try
			{
				var memoryStack = MemoryStack.New(appContainer, appEngine);
				appContainer.GetInstance<IMemoryStackAccessor>().Current = memoryStack;
				var context = new PLangContext(memoryStack, appEngine, ExecutionMode.Console);
				appContainer.GetInstance<IPLangContextAccessor>().Current = context;
				appEngine.Init(appContainer);

				var (_, error) = await appEngine.Run("Start.goal", context);
				return error != null || appEngine.AppError != null ? 1 : 0;
			}
			finally
			{
				appContainer.Dispose();
			}
		}

		/// <summary>Ends the app: nothing keeps it alive, so its Run returns and its container is disposed.</summary>
		private static void StopApp(ServiceContainer? appContainer, RunByParentState state)
		{
			if (appContainer == null) return;
			try { appContainer.GetInstance<IEngine>().KeepAliveRegistry.Clear(); }
			catch (ObjectDisposedException) { }
			state.ChannelOpened.TrySetResult();
		}

		public const string StdioKeepAliveKind = "stdio-listen";

		/// <summary>
		/// Runs a call from the other side on a context of its own: onIncoming first, then the goal. The other side is
		/// trusted only as far as onIncoming allows, so the call is an external one with no identity.
		/// </summary>
		private Func<ChannelRequest, Task<(object?, IError?)>> Dispatcher(GoalToCallInfo onIncoming)
		{
			var scope = new GoalCallScope(pseudoRuntime, IncomingCall.RootEngine(engine), contextAccessor, fileSystem.RootDirectory, goal, goalStep);
			return request => GoalCalls.Handle(scope, onIncoming, request.Goal, request.Parameters, request.Identity);
		}

		/// <summary>
		/// A call over the channel is signed with this app's identity and verified with the identity of the other side, as
		/// in iroh and on a named pipe, so the goal that is called has the caller's identity as %Identity%.
		/// </summary>
		private void SignWithIdentity(ProcessChannel channel)
		{
			channel.Sign = async payload => JsonConvert.SerializeObject(await signingService.Sign(payload, null, 60));
			channel.Verify = async (signature, payload) =>
			{
				SignedMessage? signed;
				try { signed = JsonConvert.DeserializeObject<SignedMessage>(signature); }
				catch (JsonException) { signed = null; }
				if (signed == null) return (null, "the signature could not be read");

				var (verified, error) = await signingService.VerifySignature(signed, null, payload);
				if (error != null || verified == null) return (null, error?.Message ?? "the signature is not valid");
				return (verified.Identity?.ToString(), null);
			};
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

		/// <summary>How long a process lives: until it exits (the step waits), as long as the goal that owns it (Start),
		/// or beside the app until it is stopped or the app ends (only steps built before Start).</summary>
		private enum Lifetime { UntilExit, OwnedByGoal, BesideApp }

		/// <summary>Where each line and the exit go. A stream with no handler keeps its lines in %t.output% / %t.error%.</summary>
		private record LineHandlers(Func<PlangProcess, string, Task>? Output, Func<PlangProcess, string, Task>? Error, Func<PlangProcess, int, Task>? Exit);

		private async Task<(PlangProcess?, IError?, Properties?)> RunProcess(string appExecutableName, List<string>? parameters,
			string? pathToWorkingDirInTerminal, string? input, Dictionary<string, object?>? environment, bool hideTerminal,
			string? parseWith, string? name, LineHandlers lines, Lifetime lifetime, GoalToCallInfo? onIncoming = null,
			Func<ChannelRequest, Task<(object?, IError?)>>? onRequest = null, Action<PlangProcess>? started = null)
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

			// A plang app that is started here, directly or through a script, gets the system folders of this app and those above it
			var systemFolders = SystemLayers.ForChild(fileSystem);
			if (systemFolders.Count > 0) startInfo.Environment[SystemLayers.EnvironmentVariable] = string.Join(System.IO.Path.PathSeparator, systemFolders);
			else startInfo.Environment.Remove(SystemLayers.EnvironmentVariable);

			var process = new PlangProcess(startInfo, name ?? appExecutableName);

			// With the parse template's stderr "output", standard error is part of the output, in the order lines arrive
			// across the two streams (not the order the program wrote them).
			var stderrMode = parser?.Stderr ?? TerminalParser.StderrMode.Error;
			Func<string, Task> onOutput = lines.Output == null ? line => { process.AddOutput(line); return Task.CompletedTask; } : line => lines.Output(process, line);
			Func<string, Task> onError = lines.Error != null ? line => lines.Error(process, line)
				: stderrMode == TerminalParser.StderrMode.Output ? line => { process.AddError(line); process.AddOutput(line); return Task.CompletedTask; }
				: line => { process.AddError(line); return Task.CompletedTask; };

			// A line of the conversation with a plang app (`call goal X in %t%`) is not output of the program.
			var outputLine = onOutput;
			onOutput = line => ProcessChannel.IsChannelLine(line) ? process.Channel.Receive(line) : outputLine(line);
			if (onIncoming != null && !string.IsNullOrEmpty(onIncoming.Name)) process.Channel.OnRequest = Dispatcher(onIncoming);
			if (onRequest != null) process.Channel.OnRequest = onRequest;
			SignWithIdentity(process.Channel);
			// Before it runs: what it asks at once must find it.
			started?.Invoke(process);

			try
			{
				process.Start(onOutput, onError, lines.Exit == null ? null : exitCode => lines.Exit(process, exitCode));
			}
			catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
			{
				return (null, new ProgramError($"Could not start {appExecutableName}: {ex.Message}", goalStep, function, Exception: ex), null);
			}

			// The goal of this step owns the process, also when the step writes it to no variable.
			if (lifetime == Lifetime.BesideApp) CallStack.OwnByApp(process);
			else context.CallStack.Own(process);

			// The program reads standard input until it is closed. A step that waits, or gives input, closes it; a
			// program the step only starts keeps it open for `write out ... to %t%`.
			if (input != null || lifetime == Lifetime.UntilExit) await process.CloseInput(input);

			if (lifetime != Lifetime.UntilExit)
			{
				var root = RootEngine();
				root.KeepAliveRegistry.Add(ProcessKeepAliveKind, process.Name, process);
				_ = process.Completion.ContinueWith(_ => root.KeepAliveRegistry.Remove(process, ProcessKeepAliveKind, dispose: false), TaskScheduler.Default);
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
