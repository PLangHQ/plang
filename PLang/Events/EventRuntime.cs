using AngleSharp.Html;
using LightInject;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PLang.Building.Model;
using PLang.Building.Parsers;
using PLang.Container;
using PLang.Errors;
using PLang.Errors.Builder;
using PLang.Errors.Events;
using PLang.Errors.Interfaces;
using PLang.Errors.Runtime;
using PLang.Exceptions;
using PLang.Interfaces;
using PLang.Models;
using PLang.Modules.CallGoalModule;
using PLang.Runtime;
using PLang.Utils;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.Intrinsics.Arm;
using System.Text.RegularExpressions;
using static PLang.Modules.BaseBuilder;
using static PLang.Utils.VariableHelper;

namespace PLang.Events
{

	public interface IEventRuntime
	{
		Task<List<EventBinding>> GetBuilderEvents();
		Task<List<EventBinding>> GetRuntimeEvents();
		bool GoalHasBinding(Goal goal, EventBinding eventBinding);
		bool IsStepMatch(GoalStep step, EventBinding eventBinding);
		IError Load(bool builder = false);
		Task<(object? Variables, IBuilderError? Error)> RunBuildGoalEvents(string eventType, Goal goal);
		Task<(object? Variables, IBuilderError? Error)> RunBuildStepEvents(string eventType, Goal goal, GoalStep step, int stepIdx);
		Task<(object? Variables, IError? Error)> RunGoalEvents(string eventType, Goal goal, bool isBuilder = false);
		Task<(object? Variables, IError? Error)> RunStartEndEvents(string eventType, string eventScope, Goal goal, bool isBuilder = false);
		Task<(object? Variables, IError? Error)> RunStepEvents(string eventType, Goal goal, GoalStep step, bool isBuilder = false);
		Task<(object? Variables, IError Error)> RunOnErrorStepEvents(IError error, Goal goal, GoalStep step, bool isBuilder = false);
		Task<(object? Variables, IError Error)> RunGoalErrorEvents(Goal goal, int goalStepIndex, IError error, bool isBuilder = false);
		Task<(object? Variables, IError? Error)> AppErrorEvents(IError error);
		Task RunLlmCallEvents(PLang.Models.LlmCallUsage call);

		Task<(object? Variables, IError? Error)> RunOnModuleError(MethodInfo method, IError error, Exception ex);
		IError? Reload();
	}
	public class EventRuntime : IEventRuntime
	{
		private readonly IPLangFileSystem fileSystem;
		private readonly PrParser prParser;
		private readonly PLangAppContext appContext;
		private readonly IPLangContextAccessor contextAccessor;
		private readonly ILogger logger;
		private readonly IEngine engine;
		private readonly IPseudoRuntime pseudoRuntime;
		private List<EventBinding>? runtimeEvents = null;
		private List<EventBinding>? builderEvents = null;
		internal int RuntimeEventCount => runtimeEvents?.Count ?? 0;
		internal int BuilderEventCount => builderEvents?.Count ?? 0;
		private IServiceContainer? container;
		public EventRuntime(IPLangFileSystem fileSystem, PrParser prParser, PLangAppContext appContext, IPLangContextAccessor contextAccessor, ILogger logger, IEngine engine, IPseudoRuntime pseudoRuntime)
		{
			this.fileSystem = fileSystem;
			this.prParser = prParser;
			this.appContext = appContext;
			this.contextAccessor = contextAccessor;
			this.logger = logger;
			this.engine = engine;
			this.pseudoRuntime = pseudoRuntime;
			PLang.Services.LlmService.LlmCalls.Listen(appContext, RunLlmCallEvents);
		}

		/// <summary>
		/// The `after each llm call` events, with what the call used as %llmUsage%. The calls of a build are the builder's
		/// events (BuilderEvents.goal), the calls of a running app its runtime events. An event that fails is reported and
		/// the call goes on: its answer is paid for.
		/// </summary>
		public async Task RunLlmCallEvents(PLang.Models.LlmCallUsage call)
		{
			var isBuilder = AppContext.TryGetSwitch("Builder", out bool building) && building;
			var events = isBuilder ? builderEvents : runtimeEvents;
			if (events == null || contextAccessor.Current == null) return;

			foreach (var eve in events.Where(p => p.EventScope == EventScope.LlmCall).ToList())
			{
				var goalToCall = new GoalToCallInfo(eve.GoalToCall.Name, new(eve.GoalToCall.Parameters)) { Path = eve.GoalToCall.Path };
				goalToCall.Parameters.AddOrReplace(ReservedKeywords.IsEvent, true);
				goalToCall.Parameters.AddOrReplace("llmUsage", call);
				var runtimeEvent = new RuntimeEvent(eve.Id, eve.EventType, eve.EventScope, goalToCall, eve.GoalStep!);

				var result = await pseudoRuntime.RunGoal(engine, contextAccessor, "/", goalToCall, eve.Goal, true,
					isolated: !eve.IsLocal, disableOsGoals: !eve.IncludeOsGoals && !eve.IsSystem && eve.Goal?.SystemLayer == null, runtimeEvent: runtimeEvent, ownVariables: true);
				if (result.Error != null && result.Error is not IErrorHandled)
				{
					logger.LogError($"The event after an llm call, {eve.GoalToCall.Name}, failed: {result.Error.Message}");
				}
			}
		}




		public async Task<List<EventBinding>> GetBuilderEvents()
		{
			if (builderEvents == null)
			{
				throw new BuilderException("Events are null. GetBuilderEvents() cannot be called before Load");
			}
			return builderEvents!;
		}

		// Not async: nothing is awaited, and the compiler generated state machine and task cost an allocation on
		// every step that asks for the events. A throw happens when the method is called, where the caller awaits it.
		public Task<List<EventBinding>> GetRuntimeEvents()
		{
			if (runtimeEvents == null)
			{
				throw new RuntimeException("Events are null. GetRuntimeEvents() cannot be called before Load");
			}

			// No context when a request fails before its context is set; the app's events still apply.
			var contextBindings = contextAccessor.Current?.EventBindings;
			if (contextBindings != null && contextBindings.Count > 0)
			{
				var events = new List<EventBinding>();
				events.AddRange(contextBindings);
				events.AddRange(runtimeEvents);
				return Task.FromResult(events);
			}
			return Task.FromResult(runtimeEvents!);
		}

		public IError? Reload()
		{
			var error = Load(true);
			if (error != null) return error;

			error = Load(false);
			if (error != null) return error;

			return null;
		}


		public (PLangContext?, IError?) GetContext()
		{
			var context = contextAccessor?.Current;
			if (context != null) return (context, null);

			var caError = new Error($"Context accessor null running event", StatusCode: 500);
			return (null, caError);

		}

		public IError? Load(bool isBuilder = false)
		{
			Stopwatch stopwatch = Stopwatch.StartNew();

			var events = new List<EventBinding>();
			// The nearest system layer that has each event of the system folders
			var layerOfEvent = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);


			logger.LogTrace($" - Load events files - {stopwatch.ElapsedMilliseconds}");
			var eventsFiles = prParser.GetEventsFiles(isBuilder);
			logger.LogTrace($" - Done loading events files({eventsFiles.Count}) - {stopwatch.ElapsedMilliseconds}");

			if (eventsFiles == null) return null;

			foreach (var goal in eventsFiles)
			{
				logger.LogTrace($" - Load file {goal.GoalName} - {stopwatch.ElapsedMilliseconds}");

				foreach (var step in goal.GoalSteps)
				{
					if (step.EventBinding == null) continue;

					// dont run event that is meant for debug mode
					if (!ShouldRunEvent(step.EventBinding.RunOnlyOnStartParameter))
					{
						continue;
					}

					var eventBinding = events.FirstOrDefault(p => p == step.EventBinding);
					if (eventBinding != null) continue;

					// The same event in two system layers: the nearer one replaces the one behind it
					if (goal.SystemLayer is int layer)
					{
						var trigger = step.EventBinding.Trigger;
						if (layerOfEvent.TryGetValue(trigger, out var nearer) && nearer != layer) continue;
						layerOfEvent[trigger] = layer;
					}

					bool isLocal = goal.AbsolutePrFolderPath.StartsWith(fileSystem.Path.Join(fileSystem.RootDirectory, ".build"));
					var binding = step.EventBinding with { Goal = goal, GoalStep = step, IsOnStep = false, IsLocal = isLocal, IsSystem = goal.IsSystem };
					events.Add(binding);
				}

				if (goal.Injections?.Count > 0)
				{
					throw new Exception("Waiting for this to happen, injection should be through step, not here");

				}
				logger.LogTrace($" - Done loading file - {stopwatch.ElapsedMilliseconds}");
			}
			logger.LogDebug("Loaded {0} events", events.Count);
			// todo: wtf Ingi?
			if (isBuilder)
			{
				builderEvents = events;
			}
			else
			{
				runtimeEvents = events;
			}

			return null;
		}

		private bool ShouldRunEvent(string[]? runOnlyOnStartArguments)
		{
			if (runOnlyOnStartArguments == null || runOnlyOnStartArguments.Length == 0) return true;

			var startArgs = AppContext.GetData(ReservedKeywords.ParametersAtAppStart) as string[];
			if (startArgs == null) return false;

			foreach (var arg in runOnlyOnStartArguments)
			{
				if (startArgs.FirstOrDefault(p => p.Equals(arg, StringComparison.OrdinalIgnoreCase)) != null)
				{
					return true;
				}
			}
			return false;
		}

		public void AddToCallStack(PLangContext context, string eventType, string eventScope)
		{
			if (eventScope != "StartOfApp") return;

			var goal = new Goal() { GoalName = $"{eventType}_{eventScope}" };
			var step = new GoalStep() { Name = "Step", RelativeGoalPath = goal.RelativeGoalPath, Goal = goal };
			goal.GoalSteps.Add(step);
			context.CallStack.EnterGoal(goal);
			context.CallStack.SetCurrentStep(goal.GoalSteps[0], 0);
			context.CallStack.SetPhase(ExecutionPhase.ExecutingGoal);
		}

		public async Task<(object? Variables, IError? Error)> RunStartEndEvents(string eventType, string eventScope, Goal goal, bool isBuilder = false)
		{

			var events = (isBuilder) ? await GetBuilderEvents() : await GetRuntimeEvents();
			if (events == null) return (null, null);

			List<EventBinding> eventsToRun = events.Where(p => p.EventScope == eventScope).ToList();
			var (context, error) = GetContext();
			if (error != null) return (null, error);

			// Add to empty call stack when starting
			AddToCallStack(context, eventType, eventScope);

			for (var i = 0; i < eventsToRun.Count; i++)
			{
				var eve = eventsToRun[i];
				if (context!.CallStack.IsEventGoalInStack(eve.Id)) continue;

				var goalToCall = new GoalToCallInfo(eve.GoalToCall.Name, eve.GoalToCall.Parameters) { Path = eve.GoalToCall.Path };
				goalToCall.Parameters.AddOrReplace("!plang", new { EventUniqueId = Guid.NewGuid().ToString() });

				var runtimeEvent = new RuntimeEvent(eve.Id, eve.EventType, eve.EventScope, goalToCall, new GoalStep() { Name = "StartEndEvent", RelativeGoalPath = goal.RelativeGoalPath, Goal = goal });
				context.Event = runtimeEvent;
				logger.LogTrace("Run event type {0} on scope {1}, binding to {2} calling {3}", eventType, eventScope, eve.GoalToBindTo, goalToCall);
				bool disableSystemGoals = false;
				if (!eve.IncludeOsGoals && !eve.IsSystem && eve.Goal?.SystemLayer == null)
				{
					disableSystemGoals = true;
				}

				var task = pseudoRuntime.RunGoal(engine, contextAccessor, "", goalToCall, goal, eve.WaitForExecution, 0, 0, 0, false, false, disableSystemGoals, runtimeEvent: runtimeEvent);
				if (eve.WaitForExecution)
				{
					await task;
				}
				var result = task.Result;

				if (result.Error == null) continue;
				if (result.Error is RuntimeEventError ree) return (result.Variables, result.Error);
				if (result.Error is BuilderEventError bee) return (result.Variables, result.Error);

				if (isBuilder)
				{
					return (result.Variables, new BuilderEventError(result.Error.Message, eve, InitialError: result.Error));
				}
				return (result.Variables, new RuntimeEventError(result.Error.Message, eve, InitialError: result.Error));
			}

			return (null, null);

		}




		private bool HasAppBinding(EventBinding eve, IError error)
		{
			if (eve.ErrorKey != null && !eve.ErrorKey.Equals(error.Key, StringComparison.OrdinalIgnoreCase)) return false;
			if (eve.ErrorMessage != null && !error.Message.Contains(eve.ErrorMessage, StringComparison.OrdinalIgnoreCase)) return false;
			if (eve.StatusCode != null && eve.StatusCode != error.StatusCode) return false;
			if (eve.ExceptionType != null && !eve.ExceptionType.Equals(error.Exception?.GetType().FullName)) return false;
			if (eve.GoalToBindTo.Name == ".*" || eve.GoalToBindTo.Name == "*") return true;

			return false;
		}

		public async Task<(object? Variables, IBuilderError? Error)> RunBuildGoalEvents(string eventType, Goal goal)
		{

			var events = await GetBuilderEvents();
			if (events.Count == 0) return (null, null);

			appContext.AddOrReplace(ReservedKeywords.Goal, goal);

			//when EventBuildBinding exists, then new RunGoalBuildEvents needs to be created that return IBuilderError, RunGoalEvents return IError
			var result = await RunGoalEvents(eventType, goal, true);
			if (result.Error != null)
			{
				return (result.Variables, new GoalBuilderError(result.Error, goal, false));
			}
			return (result.Variables, null);
		}

		public async Task<(object? Variables, IError? Error)> RunGoalEvents(string eventType, Goal goal, bool isBuilder = false)
		{
			var events = (isBuilder) ? await GetBuilderEvents() : await GetRuntimeEvents();
			if (events == null) return (null, null);

			var (context, error) = GetContext();
			if (error != null) return (null, error);

			var goalStep = new GoalStep() { Name = $"GoalEvent_{eventType}", RelativeGoalPath = goal.RelativeGoalPath, Goal = goal };

			// A goal an event calls (a gate such as /admin/sysadmin/Authenticate) gets no goal events of its own: it matched
			// another gate's `before each goal in "/admin/.*"`, that nested event ran first and set %!Event.SourceGoal% to
			// the gate, so the gate saw itself as the page it guards.
			if (events.Any(e => e.EventScope == EventScope.Goal && e.GoalToCall?.Path != null &&
				e.GoalToCall.Path.Equals(goal.RelativePrPath, StringComparison.OrdinalIgnoreCase)))
			{
				return (null, null);
			}

			var eventsToRun = events.Where(p => p.EventType == eventType && p.EventScope == EventScope.Goal).ToList();
			List<ObjectValue> Variables = new();
			for (var i = 0; i < eventsToRun.Count; i++)
			{
				var eve = eventsToRun[i];
				if (context.CallStack.IsEventGoalInStack(eve.Id)) continue;

				if (!GoalHasBinding(goal, eve)) continue;

				// The goal the event fired for is the source (%!Event.SourceStep%, %!Event.SourceGoal%) and the calling goal of
				// the event goal: `end goal, and previous` in the event goal ends the event goal and that goal.
				var result = await Run(eve, goal, goalStep, isBuilder: isBuilder);
				if (result.Error != null) return (Variables, result.Error);

				// Every binding that matches the goal must run. Returning on the first event that
				// produced variables meant a second `before each goal` on the same goal never fired.
				if (result.Variables is IEnumerable<ObjectValue> vars) Variables.AddRange(vars);
			}
			return (Variables, null);
		}



		public async Task<(object? Variables, IBuilderError? Error)> RunBuildStepEvents(string eventType, Goal goal, GoalStep step, int stepIdx)
		{
			var (vars, error) = await RunStepEvents(eventType, goal, step, true);
			if (error != null) return (vars, new BuilderError(error));
			return (vars, null);
		}


		public async Task<(object? Variables, IError? Error)> RunStepEvents(string eventType, Goal goal, GoalStep step, bool isBuilder = false)
		{
			var events = (isBuilder) ? await GetBuilderEvents() : await GetRuntimeEvents();
			if (events == null) return (null, null);

			var (context, error) = GetContext();
			if (error != null) return (null, error);

			// Runs for every step. The step bindings used to be copied into a new list with LINQ first, which
			// allocated even when no binding is a step binding (the normal case). The list is walked in place:
			// the list is not changed while it is used (a reload assigns a new list, and bindings of the request
			// are copied into a new list by GetRuntimeEvents), and the count is read once.
			var count = events.Count;
			for (var i = 0; i < count && i < events.Count; i++)
			{
				var eve = events[i];
				if (eve.EventType != eventType || eve.EventScope != EventScope.Step) continue;
				if (context!.CallStack.IsEventGoalInStack(eve.Id)) continue;

				if (GoalHasBinding(goal, eve) && IsStepMatch(step, eve))
				{
					(var variables, error) = await Run(eve, step.Goal, step, isBuilder: isBuilder);
					if (error != null && error is not IErrorHandled) return (variables, error);
				}
			}
			return (null, null);
		}

		public async Task<(object? Variables, IError? Error)> AppErrorEvents(IError error)
		{
			var events = await GetRuntimeEvents();
			if (events == null) return (null, error);

			var eventsToRun = events.Where(p => p.EventScope == EventScope.AppError).ToList();
			if (eventsToRun.Count == 0) return (null, error);

			List<object?> variables = new();
			var (context, contextError) = GetContext();
			if (contextError != null)
			{
				error.ErrorChain.Add(contextError);
				return (null, error);
			}

			AddToCallStack(context, "After", "AppError");

			foreach (var eve in eventsToRun)
			{
				if (!HasAppBinding(eve, error)) continue;
				 
				var step = (context != null) ? context.CallingStep : error.Step;

				var result = await Run(eve, error.Goal, step, error);
				if (result.Error == error) continue;

				// A handler that throws its own message (`throw error "Not allowed here", 403`) answers with it, in place of
				// the error it handled. It is not IErrorHandled, so it was only chained and the original message went out.
				if (result.Error is UserInputError)
				{
					error = result.Error;
				}
				else if (result.Error != null && result.Error is not IErrorHandled)
				{
					error.ErrorChain.Add(result.Error);
				}
				else if (result.Error is IErrorHandled || result.Error is UserInputError)
				{
					error = result.Error;
				}
				else
				{
					error = null;
				}
				break;

			}

			return (null, error);
		}

		public async Task<(object? Variables, IError? Error)> RunGoalErrorEvents(Goal goal, int goalStepIndex, IError error, bool isBuilder = false)
		{

			var bindings = (isBuilder) ? await GetBuilderEvents() : await GetRuntimeEvents();
			if (bindings == null) return (null, error);

			var step = (goalStepIndex != -1 && goalStepIndex < goal.GoalSteps.Count) ? goal.GoalSteps[goalStepIndex] : null;
			var eventsToRun = bindings.Where(p => p.EventScope == EventScope.GoalError).ToList();

			if (eventsToRun.Count == 0) return (null, error);

			var (context, cError) = GetContext();
			if (cError != null)
			{
				error.ErrorChain.Add(cError);
				return (null, error);
			}

			List<object?>? Variables = new();
			for (var i = 0; i < eventsToRun.Count; i++)
			{
				var eve = eventsToRun[i];
				if (context!.CallStack.IsEventGoalInStack(eve.Id)) continue;
				if (!GoalHasBinding(goal, eve) || !HasAppBinding(eve, error)) continue;

				var result = await Run(eve, goal, step, error);
				if (result.Error == error) continue;

				if (result.Error != null && result.Error is not IErrorHandled)
				{
					error.ErrorChain.Add(result.Error);
				}
				else if (result.Error is IErrorHandled || result.Error is UserInputError)
				{
					error = result.Error;
				}
				else
				{
					error = null;
				}
				break;
			}

			return (null, error);
		}



		public async Task<(object? Variables, IError? Error)> RunOnErrorStepEvents(IError error, Goal goal, GoalStep step, bool isBuilder = false)
		{
			if (error is EndGoal)
			{
				return (null, error);
			}

			var bindings = (isBuilder) ? await GetBuilderEvents() : await GetRuntimeEvents();
			if (bindings == null) return (null, error);

			List<EventBinding> eventsToRun = new();
			eventsToRun.AddRange(bindings.Where(p => p.EventType == EventType.Before && p.EventScope == EventScope.StepError).ToList());

			var errorHandler = StepHelper.GetErrorHandlerForStep(step.ErrorHandlers, error);
			if (errorHandler != null)
			{
				if (errorHandler.GoalToCall != null)
				{
					var goalToBindTo = new GoalToBindTo(goal.RelativeGoalPath);

					var eventBinding = new EventBinding(EventType.Before, EventScope.StepError, goalToBindTo, errorHandler.GoalToCall,
						true, step.Number, step.Text, true, null, errorHandler.IgnoreError, errorHandler.Key, errorHandler.Message,
						errorHandler.StatusCode, IsLocal: true, IsOnStep: true)
					{
						Goal = goal,
						GoalStep = step,
						// A step of a system goal calls system goals, in `on error call X` as anywhere else.
						IsSystem = goal.IsSystem
					};

					eventsToRun.Add(eventBinding);
				}
				else if (errorHandler.IgnoreError)
				{
					if (AppContext.TryGetSwitch(ReservedKeywords.DetailedError, out bool isDetailedError))
					{
						ShowLogError(goal, step, error);
					}

					return (null, null);
				}
			}

			eventsToRun.AddRange(bindings.Where(p => p.EventType == EventType.After && p.EventScope == EventScope.StepError).ToList());

			// plang's own offer to rebuild a .pr is a question to a person at the terminal. With input from a pipe or a file
			// (a daemon, an app started by another) no one answers and the app stood still: the error goes to the caller.
			if (Console.IsInputRedirected)
			{
				eventsToRun.RemoveAll(p => p.IsSystem && p.GoalToCall.Name.EndsWith("HandleBadInstructionFile", StringComparison.OrdinalIgnoreCase));
			}

			if (eventsToRun.Count == 0)
			{
				return (null, error);
			}

			var (context, cError) = GetContext();
			if (cError != null)
			{
				error.ErrorChain.Add(cError);
				return (null, error);
			}

			foreach (var eve in eventsToRun)
			{
				// The builder builds steps in parallel on one call stack, so an event frame another
				// step's error opened is still there when this step asks; the builder guards
				// against a loop itself, one event driven rebuild per step.
				if (!isBuilder && context!.CallStack.IsEventGoalInStack(eve.Id)) continue;
				if (GoalHasBinding(goal, eve) && IsStepMatch(step, eve) && EventMatchesError(eve, error))
				{
					var eventError = await Run(eve, goal, step, error);

					if (eventError.Error == error) continue;

					if (eventError.Error != null && eventError.Error is not IErrorHandled)
					{
						error.ErrorChain.Add(eventError.Error);
					}
					else if (eventError.Error is IErrorHandled || eventError.Error is UserInputError)
					{
						error = eventError.Error;
					}
					else
					{
						error = null;
					}

					break;
				}

			}

			return (null, error);
		}


		public async Task<(object? Variables, IError? Error)> RunOnModuleError(MethodInfo method, IError error, Exception ex)
		{
			var bindings = await GetRuntimeEvents();
			if (bindings == null) return (null, error);

			List<EventBinding> eventsToRun = new();
			eventsToRun.AddRange(bindings.Where(p => p.EventScope == EventScope.ModuleError).ToList());

			if (eventsToRun.Count == 0)
			{
				return (null, error);
			}

			var (context, cError) = GetContext();
			if (cError != null)
			{
				error.ErrorChain.Add(cError);
				return (null, error);
			}

			var goal = error.Goal;
			var step = error.Step;

			foreach (var eve in eventsToRun)
			{
				if (context!.CallStack.IsEventGoalInStack(eve.Id)) continue;
				if (EventMatchesError(eve, error))
				{
					var eventError = await Run(eve, goal, step, error);
					if (eventError.Error != null) return (eventError.Variables, new MultipleError(error).Add(eventError.Error));

					if (eve.OnErrorContinueNextStep) return (eventError.Variables, null);

					return (eventError.Variables, new ErrorHandled(error));
				}

			}


			return (null, error);
		}

		private void ShowLogError(Goal? goal, GoalStep? step, IError error)
		{
			// when running in --debug or --csdebug mode write out to log an error happened
			string stepText = "";
			if (step != null)
			{
				stepText = $" at {(step.Text ?? "").ReplaceLineEndings("").MaxLength(20, "...")} - {step.RelativeGoalPath}:{step.LineNumber}";
			}
			string goalText = "Error";
			if (goal != null)
			{
				goalText = $"Goal {goal.GoalFileName} had error";
			}
			logger.LogError($"[Error] - {goalText}{stepText} - {error.Message?.ReplaceLineEndings("")}");
		}

		private async Task<(object? Variables, IError? Error)> Run(EventBinding eve, Goal sourceGoal, GoalStep sourceStep, IError? error = null, bool isBuilder = false)
		{
			if (eve.GoalToCall.Name.StartsWith("apps/") || eve.GoalToCall.Name.StartsWith("/apps/"))
			{
				throw new Exception($"Callling app from event is not supported. {ErrorReporting.CreateIssueNotImplemented}");
			}

			try
			{
				if (error != null && AppContext.TryGetSwitch(ReservedKeywords.DetailedError, out bool isDetailedError))
				{
					ShowLogError(sourceStep?.Goal, sourceStep, error);
				}

				var goalToCall = new GoalToCallInfo(eve.GoalToCall.Name, eve.GoalToCall.Parameters) { Path = eve.GoalToCall.Path };
				
				goalToCall.Parameters.AddOrReplace(ReservedKeywords.IsEvent, true);
				goalToCall.Parameters.AddOrReplace(ReservedKeywords.Error, error);

				var (context, cError) = GetContext();
				if (cError != null)
				{
					if (error == null) return (null, cError);
					error.ErrorChain.Add(cError);
					return (null, error);
				}
				var runtimeEvent = new RuntimeEvent(eve.Id, eve.EventType, eve.EventScope, goalToCall, sourceStep ?? eve.GoalStep);
				context!.Event = runtimeEvent;
				context.CallingStep = sourceStep;

				goalToCall.Parameters.AddOrReplace(ReservedKeywords.Event, runtimeEvent);

				logger.LogTrace("Run event type {0} on scope {1}, binding to {2} calling {3}", eve.EventType.ToString(), eve.EventScope.ToString(), eve.GoalToBindTo, goalToCall);


				Task<(IEngine Engine, object? Variables, IError? Error)> task;


				bool disableSystemGoals = false;
				if (!eve.IncludeOsGoals && !eve.IsSystem && eve.Goal?.SystemLayer == null)
				{
					disableSystemGoals = true;
				}

				task = pseudoRuntime.RunGoal(engine, contextAccessor, "/", goalToCall, sourceGoal, eve.WaitForExecution, 0, 0, 0, false, !eve.IsLocal, disableSystemGoals, runtimeEvent: runtimeEvent);


				if (eve.WaitForExecution)
				{
					try
					{
						await task;
					}
					catch { }
				}

				context.Event = null;

				if (task.Exception != null)
				{
					var exception = task.Exception.InnerException ?? task.Exception;
					if (isBuilder)
					{
						return (null, new BuilderEventError(exception.Message, eve, sourceGoal, sourceStep, Exception: exception));
					}
					return (null, new RuntimeEventError(exception.Message, eve, sourceGoal, sourceStep, Exception: exception));
				}

				var result = task.Result;


				object? Variables = null;
				if (result.Variables != null)
				{
					Variables = result.Variables;
					/*
					foreach (var parameter in result.Variables)
					{
						memoryStack.Put(parameter.Key, parameter.Value);
					}*/
				}
				else if (result.Error is Return r)
				{
					Variables = r.Variables;
				}

				//if (result.Error is null or IErrorHandled) return (Variables, null);
				//if (result.Error is IUserInputError) return (Variables, result.Error);
				if (result.Error is EndGoal endGoal && !endGoal.Terminate)
				{
					// An end goal that ends only the event goal (`end goal`) stays in it. One that ends the goal the event
					// fired for or a goal above it (`end goal, and previous`) is passed on.
					if (EndsGoalOrAbove(sourceGoal, endGoal))
					{
						return (Variables, endGoal);
					}
					return (result.Variables, null);
				}
				if (result.Error == null) return (Variables, null);
				if (result.Error is IErrorHandled eh) return (Variables, eh);
				if (result.Error is IUserInputError ude)
				{
					return (Variables, ude);
				}
				if (result.Error == error) return (Variables, error);

				if (isBuilder)
				{
					return (Variables, new BuilderEventError(result.Error.Message, eve, result.Error.Goal, result.Error.Step, result.Error.Key, result.Error.StatusCode, true, result.Error.Exception, InitialError: result.Error));
				}
				return (Variables, new RuntimeEventError(result.Error.Message, eve, result.Error.Goal, result.Error.Step, result.Error.Key, result.Error.StatusCode, result.Error.Exception, InitialError: result.Error));
			}
			catch (Exception ex)
			{
				throw;
			}


		}



		/// <summary>
		/// True when endGoal ends goal or one of the goals that called it.
		/// </summary>
		private static bool EndsGoalOrAbove(Goal? goal, EndGoal endGoal)
		{
			if (endGoal.EndingGoal == null) return false;
			int counter = 0;
			while (goal != null && counter++ < 100)
			{
				if (goal.RelativePrPath.Equals(endGoal.EndingGoal.RelativePrPath)) return true;
				goal = goal.ParentGoal;
			}
			return false;
		}

		private bool EventMatchesError(EventBinding eve, IError error)
		{
			if (eve.ErrorKey != null && (eve.ErrorKey == "*" || eve.ErrorKey.Equals(error.Key, StringComparison.OrdinalIgnoreCase))) return true;
			if (eve.ErrorMessage != null && error.Message.Contains(eve.ErrorMessage, StringComparison.OrdinalIgnoreCase)) return true;
			if (eve.StatusCode != null && eve.StatusCode == error.StatusCode) return true;
			if (eve.ExceptionType != null && Type.GetType(eve.ExceptionType) == error.Exception?.GetType()) return true;

			return (string.IsNullOrEmpty(eve.ErrorKey) && string.IsNullOrEmpty(eve.ErrorMessage) && string.IsNullOrEmpty(eve.ExceptionType) && eve.StatusCode == null);
		}




		/*
		 * 
		 */
		public bool IsStepMatch(GoalStep step, EventBinding eventBinding)
		{
			if (!eventBinding.IsLocal && step.Goal.IsSystem && !eventBinding.IncludeOsGoals) return false;
			if (eventBinding.StepNumber == null && eventBinding.StepText == null) return true;
			if (eventBinding.StepNumber != null && step.Number == eventBinding.StepNumber)
			{
				return true;
			}


			if (eventBinding.StepText != null && step.Text.ToLower().Contains(eventBinding.StepText.ToLower()))
			{
				return true;
			}
			return false;

		}


		/*
		 * Maybe to liberal at adding events to method. With great power comes great responsibility.
		 * 
		 * To prevent accidental overloading, event binding defaults to only bind to public goals.
		 * 
		 * GoalToBindTo = Hello => Binds to any goal name called Hello in current app, if multiple then it will bind to all
		 * GoalToBindTo = Hello.goal => Binds to goal in files Hello.goal in current app, user can define to bind to private goals, if multiple then it will bind to all
		 * GoalToBindTo = api/* => Binds to any goal with in api folder, if multiple then it will bind to all
		 * GoalToBindTo = SampleApp.Hello => Binds to any goal name called Hello in /apps/SampleApp, if multiple then it will bind to all
		 * GoalToBindTo = GenerateData(.goal)?:ProcessFile => Binds to any goal name called ProcessFile in the GenerateData.goal, if multiple then it will bind to all
		 */

		public bool IsGoalInEventCallstack(Goal goal, string path, int level = 0, List<string>? callStackGoals = null)
		{
			if (level == 100)
			{
				string parent = (goal.ParentGoal != null) ? goal.ParentGoal.GoalName : "";
				logger.LogError($"To deep IsGoalInEventCallstack. goalName:{goal.GoalName} | path:{path} | parent:'{parent}'");
				return false;
			}



			if (goal.RelativePrPath == path) return true;
			if (goal.ParentGoal == null) return false;
			if (callStackGoals?.Contains(goal.ParentGoal.RelativePrPath) == true) return false;

			/*
			 * TODO: fix this
			 * 
			 * List<string> callStack is a fix, the ParentGoal should not be set on goal object
			 * it should be set on CallStack object that needs to be created, goal object should
			 * not change at runtime. this is because if same goal is called 2 or more times
			 * in a callstack, the parent goal is overwritten
			 * */
			if (callStackGoals == null) callStackGoals = new();
			callStackGoals.Add(goal.ParentGoal.RelativePrPath);

			return IsGoalInEventCallstack(goal.ParentGoal, path, ++level, callStackGoals);
		}

		// An error event on the first goal of a run with no caller (see PLangContext.RunStartDepth).
		private bool IsFirstGoalOfRun(Goal goal, EventBinding eventBinding)
		{
			if (eventBinding.EventScope != EventScope.StepError && eventBinding.EventScope != EventScope.GoalError) return false;

			var context = contextAccessor.Current;
			if (context?.RunStartDepth == null) return false;
			return context.CallStack.GoalAt(context.RunStartDepth.Value)?.RelativePrPath == goal.RelativePrPath;
		}

		public bool GoalHasBinding(Goal goal, EventBinding eventBinding)
		{
			if (goal.Visibility == Visibility.Private && !eventBinding.IncludePrivate && !IsFirstGoalOfRun(goal, eventBinding) || eventBinding.GoalToBindTo == null) return false;
			if (!eventBinding.IsLocal)
			{
				if (goal.IsSystem && !eventBinding.IncludeOsGoals) return false;
			}

			if (IsGoalInEventCallstack(goal, eventBinding.GoalToCall.Path)) return false;

			string goalToBindTo = Regex.Replace(eventBinding.GoalToBindTo.Name.ToLower(), @"(?<!\(\?)!", "");
			// GoalToBindTo = Hello
			if (!goalToBindTo.Contains(".") && !goalToBindTo.Contains("*") && !goalToBindTo.Contains("/") && !goalToBindTo.Contains(@"\") && !goalToBindTo.Contains(":"))
			{
				if (goalToBindTo.StartsWith("^") || goalToBindTo.EndsWith("$"))
				{
					return Regex.IsMatch(goal.GoalName, goalToBindTo, RegexOptions.IgnoreCase);
				}
				return goal.GoalName.ToLower() == goalToBindTo;
			}

			// GoalToBindTo = Hello.goal
			if (goalToBindTo.Contains(".") && fileSystem.Path.GetExtension(goalToBindTo) == ".goal")
			{
				var result = goal.GoalFileName.ToLower() == goalToBindTo || goal.RelativeGoalPath.Equals(goalToBindTo.AdjustPathToOs(), StringComparison.OrdinalIgnoreCase);
				return result;
			}

			if (goalToBindTo.Contains("*"))
			{
				return IsMatchingStarPattern(goal, goalToBindTo);
			}

			if (goalToBindTo.Contains(":"))
			{
				string[] bindings = goalToBindTo.Split(":", StringSplitOptions.RemoveEmptyEntries);
				string goalFileName = fileSystem.Path.GetExtension(bindings[0]) == ".goal" ? bindings[0] : bindings[0] + ".goal";
				goalFileName = ChangeDirectorySeperators(goalFileName);

				return goal.RelativeGoalPath.ToLower() == goalFileName && goal.GoalName.ToLower() == bindings[1].ToLower();
			}

			// GoalToBindTo = AppName.StepName
			if (goalToBindTo.Contains(".") && goal.AppName != fileSystem.Path.DirectorySeparatorChar.ToString())
			{
				string[] bindings = goalToBindTo.Split(".", StringSplitOptions.RemoveEmptyEntries);
				if (goal.AppName.ToLower() != bindings[0].ToLower()) return false;

				return goal.GoalName.ToLower() == bindings[1].ToLower();
			}


			return false;
		}

		private string ChangeDirectorySeperators(string path)
		{
			path = path.TrimStart('^');
			path = path.Replace(@"\", @"/");
			if (!path.StartsWith(@"/")) path = @"/" + path;
			if (path == "/*")
			{
				path = path.Replace("*", ".*");
			}

			return path.ToLower();
		}

		private bool IsMatchingStarPattern(Goal goal, string goalToBindTo)
		{
			// A goal of the runtime (system/events/SetupApp) is not under the app's build folder; its path is taken from
			// its own app root, so `^/(?!events/).*` leaves out its events/ as well, not only the app's.
			var goalRelativeFolderPath = goal.SystemLayer == null && goal.AbsolutePrFolderPath.StartsWith(fileSystem.BuildPath, StringComparison.OrdinalIgnoreCase)
				? goal.AbsolutePrFolderPath.Substring(fileSystem.BuildPath.Length)
				: Regex.Replace(goal.RelativePrFolderPath ?? "", @"^[\\/]?\.build(?=[\\/]|$)", "");
			goalToBindTo = ChangeDirectorySeperators(goalToBindTo);
			goalRelativeFolderPath = ChangeDirectorySeperators(goalRelativeFolderPath);
			if (goal.Visibility == Visibility.Public && !goalRelativeFolderPath.EndsWith("/")) goalRelativeFolderPath += "/";

			return Regex.IsMatch(goalRelativeFolderPath, @"^" + goalToBindTo + "$", RegexOptions.IgnoreCase);

		}


	}

}
