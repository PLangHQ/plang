using PLang.Building.Model;
using PLang.Errors;
using PLang.Events;
using PLang.Exceptions;
using PLang.Events.Types;
using PLang.Models;
using PLang.Modules;
using PLang.Utils;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;

namespace PLang.Runtime;

/// <summary>
/// The goals a run is in, innermost on top.
/// A value that must be disposed (a started program, a stream) belongs to the goal that first writes it to a variable.
/// When that goal ends it is disposed, unless the goal returns it (`return %x%`): then the goal that called it owns it,
/// and so on up. Documentation/VariableLifetime.md.
/// </summary>
public class CallStack
{
	private readonly ConcurrentStack<CallStackFrame> _frames = new();
	private readonly object _peekActLock = new();

	// The owner of every owned value, across all runs: a value handed on (a goal's parameter, a goal called without
	// waiting, a cache) keeps the owner it has. The owner is a frame, or App for a value that lives until the app ends.
	private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, object> owners = new();
	private static readonly object App = new();

	/// <summary>The current goal owns the value, when nothing owns it yet and it must be disposed.</summary>
	public void Own(object? value)
	{
		if (value is not (IDisposable or IAsyncDisposable)) return;
		var frame = CurrentFrameOrNull;
		if (frame == null) return;
		if (owners.TryAdd(value, frame)) frame.Owned.Add(value);
	}

	/// <summary>The value lives until the app ends, whatever goal holds it.</summary>
	public static void OwnByApp(object value)
	{
		owners.AddOrUpdate(value, App);
	}

	private CallStackFrame? CurrentFrameOrNull
	{
		get
		{
			_frames.TryPeek(out var frame);
			return frame;
		}
	}

	public CallStackFrame CurrentFrame
	{
		get
		{
			if (_frames.TryPeek(out var frame))
			{
				return frame;
			}
			throw new InvalidOperationException("No frame on CallStack. Did you forget to call EnterGoal?");
		}
	}

	public Goal CurrentGoal => CurrentFrame.Goal;
	/// <summary>The goal with this many frames under it, null when the stack is not that deep.</summary>
	public Goal? GoalAt(int depth)
	{
		var frames = _frames.ToArray(); // the current frame first
		return depth >= 0 && depth < frames.Length ? frames[frames.Length - 1 - depth].Goal : null;
	}
	/// <summary>
	/// True when a step of the app is waiting for the current goal. Under the first goal of a request, a schedule, a
	/// `dont wait` or a call from outside there are only frames that run no built step (the route, the listening goal).
	/// </summary>
	public bool HasWaitingCaller => _frames.ToArray().Skip(1).Any(frame => !frame.Goal.IsSystem && !string.IsNullOrEmpty(frame.CurrentStep?.PrFileName));
	public GoalStep? CurrentStep => CurrentFrame.CurrentStep;
	public ExecutionPhase CurrentPhase => CurrentFrame.Phase;
	public RuntimeEvent? Event => CurrentFrame.Event;
	public int Depth => _frames.Count;
	/// <summary>The deepest this call stack has been since it was created.</summary>
	public int MaxDepthSeen { get; private set; }
	public bool HasFrames => !_frames.IsEmpty;

	public const int MaxDepth = 1000;

	public CallStackFrame EnterGoal(Goal goal, RuntimeEvent? eventBinding = null)
	{
		// Check before pushing: pushing first left the stack one frame over the limit, and that
		// frame was never exited (the throw escapes before the caller's try/finally is entered),
		// so every later ExitGoal popped somebody else's frame.
		if (_frames.Count >= MaxDepth)
		{
			throw new CallStackOverflowException(
				$"Goal call stack exceeded {MaxDepth} frames entering '{goal.GoalName}'. " +
				$"A goal is recursing without a terminating condition. Most repeated goals: {GetRecursionChain()}",
				goal, _frames.Count, GetRecursionChain());
		}

		var parentFrame = CurrentFrameOrNull;
		var frame = new CallStackFrame(goal, parentFrame, eventBinding);

		_frames.Push(frame);
		int depth = _frames.Count;
		if (depth > MaxDepthSeen) MaxDepthSeen = depth;
		SetPhase(ExecutionPhase.ExecutingGoal);

		return frame;
	}

	/// <summary>
	/// The goals appearing most often on the stack, which is what identifies the runaway recursion.
	/// </summary>
	private string GetRecursionChain(int take = 5)
	{
		var counts = _frames.ToArray()
			.GroupBy(f => f.Goal?.RelativeGoalPath ?? f.Goal?.GoalName ?? "?")
			.OrderByDescending(g => g.Count())
			.Take(take)
			.Select(g => $"{g.Key} x{g.Count()}");

		return string.Join(", ", counts);
	}

	/// <summary>
	/// Ends the current goal. <paramref name="returned"/> are the values its `return` gave back. <paramref name="failed"/> is whether
	/// the goal gave an error back that nothing handled; the programs it ran (an open transaction) end by it. Without it, any error
	/// that came up in the goal counts, also one that a step's `on error` handled.
	/// </summary>
	public CallStackFrame ExitGoal(IReadOnlyCollection<object?>? returned = null, bool? failed = null)
	{
		if (!_frames.TryPop(out var frame))
		{
			throw new InvalidOperationException("No frame to exit. CallStack is empty.");
		}

		frame.Complete();
		DisposeOfDisposables(frame, failed ?? frame.HasErrors);
		DisposeOwned(frame, returned);
		return frame;
	}

	private void DisposeOwned(CallStackFrame frame, IReadOnlyCollection<object?>? returned)
	{
		if (!frame.HasOwned) return;

		_frames.TryPeek(out var caller);
		foreach (var value in frame.Owned)
		{
			if (!owners.TryGetValue(value, out var owner) || owner != frame) continue;

			if (returned != null && returned.Any(r => ReferenceEquals(r, value)))
			{
				if (caller != null)
				{
					owners.AddOrUpdate(value, caller);
					caller.Owned.Add(value);
				}
				else
				{
					// Returned out of the run's first goal, e.g. to a goal of another run that called it: the variable
					// it is written to there owns it.
					owners.Remove(value);
				}
				continue;
			}

			owners.Remove(value);
			try
			{
				if (value is IDisposable disposable) disposable.Dispose();
				else if (value is IAsyncDisposable asyncDisposable) asyncDisposable.DisposeAsync().AsTask().GetAwaiter().GetResult();
			}
			catch (Exception)
			{
				// One value that fails to dispose must not keep the others of the goal alive.
			}
		}
	}

	public void SetCurrentStep(GoalStep step, int stepIndex)
	{
		lock (_peekActLock)
		{
			if (_frames.IsEmpty)
			{
				EnterGoal(new Goal() { GoalName = "AppStart" });
			}
			CurrentFrame.SetCurrentStep(step, stepIndex);
		}
		SetPhase(ExecutionPhase.ExecutingStep);
	}

	public void CompleteCurrentStep(object? returnValue = null, IError? error = null)
	{
		CurrentFrame.CompleteCurrentStep(returnValue, error);
	}

	public void SetPhase(ExecutionPhase phase)
	{
		CurrentFrame.Phase = phase;
	}

	public void AddDisposable(IDisposable disposable)
	{
		CurrentFrame.Disposables.Add(disposable);
	}

	public void AddError(IError error)
	{
		CurrentFrame.AddError(error);
	}

	private void DisposeOfDisposables(CallStackFrame frame, bool hasErrors)
	{
		if (!frame.HasDisposables) return;

		foreach (var disposable in frame.Disposables)
		{
			if (hasErrors && disposable is BaseProgram program)
			{
				program.HasError = true;
			}
			disposable.Dispose();
		}
	}

	public bool IsInEvent => CurrentFrame.Event != null;
	public bool IsInEventScope(string scope) => CurrentFrame.Event?.EventScope == scope;

	public IReadOnlyList<CallStackFrame> GetFrames()
	{
		return _frames.ToArray();
	}

	public bool IsEventGoalInStack(string id)
	{
		if (string.IsNullOrEmpty(id)) throw new Exception("goal path should not be empty");

		return _frames
			.Where(f => f.Event != null)
			.Any(f => f.Event.Id.Equals(id, StringComparison.OrdinalIgnoreCase) == true);
	}

	public IEnumerable<ExecutedStepWithContext> GetFlatExecutionHistory()
	{
		var frames = _frames.ToArray().Reverse().ToList();

		return frames
			.SelectMany(f => f.GetExecutedSteps().Select(s => new ExecutedStepWithContext(s, f)))
			.OrderBy(s => s.Step.StartedAt);
	}

	public IEnumerable<CompressedStepGroup> GetFlatExecutionHistoryCompressed()
	{
		var allSteps = GetFlatExecutionHistory().ToList();
		if (allSteps.Count == 0) yield break;

		CompressedStepGroup? currentGroup = null;

		foreach (var item in allSteps)
		{
			if (currentGroup == null)
			{
				currentGroup = new CompressedStepGroup(item.Step, item.Frame);
			}
			else if (currentGroup.IsSameStep(item.Step, item.Frame))
			{
				currentGroup.Add(item.Step);
			}
			else
			{
				yield return currentGroup;
				currentGroup = new CompressedStepGroup(item.Step, item.Frame);
			}
		}

		if (currentGroup != null)
			yield return currentGroup;
	}

	public string GetStackTrace(bool compressed = true)
	{
		var trace = new StringBuilder();
		var frames = _frames.ToArray().Reverse();

		foreach (var frame in frames)
		{
			var eventInfo = FormatEventInfo(frame.Event);
			var status = frame.IsComplete ? $"[{frame.Duration.TotalMilliseconds:F1}ms]" : "[running]";
			trace.AppendLine($"  at {frame.Goal.GoalName}{eventInfo} ({frame.Phase}) {status}");

			var steps = compressed
				? frame.GetExecutedStepsCompressed()
				: frame.GetExecutedSteps().Select(s => new CompressedStepGroup(s, frame));

			foreach (var group in steps)
			{
				AppendStepToTrace(trace, group);
			}
		}
		return trace.ToString();
	}

	private string FormatEventInfo(RuntimeEvent? eventBinding)
	{
		if (eventBinding == null || string.IsNullOrEmpty(eventBinding.EventScope))
			return "";

		var info = $" [Event: {eventBinding.EventScope}";
		if (!string.IsNullOrEmpty(eventBinding.EventType))
			info += $".{eventBinding.EventType}";
		return info + "]";
	}

	private void AppendStepToTrace(StringBuilder trace, CompressedStepGroup group)
	{
		var step = group.Step;
		var errorMark = step.Error != null ? " ❌" : "";
		var status = step.IsComplete
			? $"[{group.TotalDuration.TotalMilliseconds:F1}ms]"
			: "[running]";
		var repeat = group.RepeatCount > 1 ? $" (×{group.RepeatCount})" : "";

		trace.AppendLine($"      step {step.Index}: {step.Step.Text}{repeat} {status}{errorMark}");
	}

	public IEnumerable<Goal> GetGoalHierarchy()
	{
		if (!HasFrames) yield break;

		var goal = CurrentFrame.Goal;
		while (goal != null)
		{
			yield return goal;
			goal = goal.ParentGoal;
		}
	}

	public SerializableCallStack ToSerializable(bool compressed = true)
	{
		return SerializableCallStack.FromCallStack(this, compressed);
	}

	public string ToJson(bool indented = false, bool compressed = true)
	{
		var serializable = ToSerializable(compressed);
		return Newtonsoft.Json.JsonConvert.SerializeObject(serializable,
			indented ? Newtonsoft.Json.Formatting.Indented : Newtonsoft.Json.Formatting.None);
	}
}

public class CallStackFrame : VariableContainer
{
	public Goal Goal { get; }
	public GoalStep? CurrentStep { get; private set; }
	public int StepIndex { get; private set; }
	public ExecutionPhase Phase { get; set; }
	public RuntimeEvent? Event { get; }
	public CallStackFrame? ParentFrame { get; }

	// Most frames never get a disposable or an error, and a ConcurrentBag is a heavy object, so they are
	// created on first use. HasDisposables/HasErrors answer without creating them.
	private ConcurrentBag<IDisposable>? _disposables;
	private ConcurrentBag<IError>? _errors;
	private ConcurrentBag<object>? _owned;
	public ConcurrentBag<IDisposable> Disposables => LazyInitializer.EnsureInitialized(ref _disposables)!;
	/// <summary>Values this goal owns: disposed when it ends, unless it returns them. See CallStack.Own.</summary>
	public ConcurrentBag<object> Owned => LazyInitializer.EnsureInitialized(ref _owned)!;
	public bool HasOwned => _owned != null && !_owned.IsEmpty;
	public ConcurrentBag<IError> Errors => LazyInitializer.EnsureInitialized(ref _errors)!;
	public bool HasDisposables => _disposables != null && !_disposables.IsEmpty;
	public bool HasErrors => _errors != null && !_errors.IsEmpty;

	// Indented steps (the body of an if) run only when the condition in THIS invocation enabled
	// them. The flag used to live on the shared GoalStep, so a goal that recursed into itself
	// from inside an if body saw the outer invocation's flags and ran steps its own condition
	// had rejected.
	private HashSet<int>? _enabledSteps;

	public void SetStepEnabled(int stepIndex, bool enabled)
	{
		if (enabled) (_enabledSteps ??= new()).Add(stepIndex);
		else _enabledSteps?.Remove(stepIndex);
	}

	public bool IsStepEnabled(int stepIndex)
	{
		return _enabledSteps != null && _enabledSteps.Contains(stepIndex);
	}

	private readonly ConcurrentQueue<ExecutedStep> _executedSteps = new();
	private ExecutedStep? _currentExecutingStep;
	// Timestamps instead of a Stopwatch object per frame (every goal call creates a frame).
	private readonly long _frameStart;
	private long _frameEnd;

	public TimeSpan Duration => Stopwatch.GetElapsedTime(_frameStart, _frameEnd != 0 ? _frameEnd : Stopwatch.GetTimestamp());
	public bool IsComplete { get; private set; }
	public bool IsEvent => Event != null;

	private const int MaxStepsPerFrame = 100_000;

	public CallStackFrame(Goal goal, CallStackFrame? parentFrame, RuntimeEvent? eventBinding = null)
	{
		Goal = goal;
		if (goal.GoalName == "SendDebug" || goal.GoalName == "SendDebugInfo")
		{
			int i = 0;
		}
		ParentFrame = parentFrame;
		Event = eventBinding;
		Phase = ExecutionPhase.None;
		_frameStart = Stopwatch.GetTimestamp();
	}

	public void SetCurrentStep(GoalStep step, int stepIndex)
	{
		_currentExecutingStep?.CompleteIfRunning(null, null);
		if (step.Goal.RelativePrPath != Goal.RelativePrPath)
		{
			//throw new Exception("Here it is");
		}
		CurrentStep = step;
		StepIndex = stepIndex;

		_currentExecutingStep = new ExecutedStep(step, stepIndex);

		if (_executedSteps.Count < MaxStepsPerFrame)
		{
			_executedSteps.Enqueue(_currentExecutingStep);
		}
	}

	public void CompleteCurrentStep(object? returnValue, IError? error)
	{
		if (_currentExecutingStep == null) return;

		_currentExecutingStep.Complete(returnValue, error);

		if (error != null)
		{
			Errors.Add(error);
		}
	}

	public void Complete()
	{
		if (IsComplete) return;

		_frameEnd = Stopwatch.GetTimestamp();
		_currentExecutingStep?.CompleteIfRunning(null, null);
		IsComplete = true;
	}

	public void AddError(IError error)
	{
		Errors.Add(error);
	}

	public int ExecutedStepCount => _executedSteps.Count;

	public IReadOnlyList<ExecutedStep> GetExecutedSteps()
	{
		return _executedSteps.ToArray();
	}

	public IEnumerable<CompressedStepGroup> GetExecutedStepsCompressed()
	{
		var steps = _executedSteps.ToArray();
		if (steps.Length == 0) yield break;

		CompressedStepGroup? currentGroup = null;

		foreach (var step in steps)
		{
			if (currentGroup == null)
			{
				currentGroup = new CompressedStepGroup(step, this);
			}
			else if (currentGroup.Step.Step.Text == step.Step.Text)
			{
				currentGroup.Add(step);
			}
			else
			{
				yield return currentGroup;
				currentGroup = new CompressedStepGroup(step, this);
			}
		}

		if (currentGroup != null)
			yield return currentGroup;
	}

	protected override CallStackFrame? GetParent() => ParentFrame;

	protected override GoalStep? GetStep() => CurrentStep;

	protected override void SetVariableOnEvent(Variable goalVariable)
	{
		if (!IsEvent) return;

		// Traverse up until we find a non-event frame, tracking the topmost frame
		var target = ParentFrame;
		CallStackFrame? topmost = null;

		while (target != null)
		{
			topmost = target;
			if (!target.IsEvent)
			{
				// Found non-event frame, add here and stop
				target._variables[goalVariable.VariableName] = goalVariable;
				return;
			}
			target = target.ParentFrame;
		}

		// All parent frames are events, add to topmost frame
		topmost?._variables[goalVariable.VariableName] = goalVariable;
	}
}

public class ExecutedStep
{
	public GoalStep Step { get; }
	public int Index { get; }
	public int LineNumber { get; }
	public DateTime StartedAt { get; }
	public DateTime? CompletedAt { get; private set; }
	public TimeSpan Duration { get; private set; }

	// The return value is only read for the call stack's type and preview. A value type or a short string is kept; any
	// other value is held weakly, so the call stack does not keep it alive: a goal that rendered a 42 MB page five times
	// held all five strings until the goal ended.
	private const int KeptStringLength = 1024;
	private object? returnValue;
	private WeakReference<object>? weakReturnValue;
	public object? ReturnValue
	{
		get
		{
			if (returnValue != null) return returnValue;
			return weakReturnValue != null && weakReturnValue.TryGetTarget(out var value) ? value : null;
		}
		private set
		{
			returnValue = null;
			weakReturnValue = null;
			if (value == null) return;
			if (value.GetType().IsValueType || value is string { Length: <= KeptStringLength })
			{
				returnValue = value;
			}
			else
			{
				weakReturnValue = new WeakReference<object>(value);
			}
		}
	}
	public IError? Error { get; private set; }
	public bool IsComplete { get; private set; }

	// A timestamp instead of a Stopwatch object per executed step.
	private readonly long _startTimestamp;

	public ExecutedStep(GoalStep step, int index)
	{
		Step = step;
		Index = index;
		LineNumber = step.LineNumber;
		StartedAt = DateTime.UtcNow;
		_startTimestamp = Stopwatch.GetTimestamp();
	}

	public void Complete(object? returnValue, IError? error)
	{
		if (IsComplete) return;

		Duration = Stopwatch.GetElapsedTime(_startTimestamp);
		CompletedAt = DateTime.UtcNow;
		ReturnValue = returnValue;
		Error = error;
		IsComplete = true;
	}

	public void CompleteIfRunning(object? returnValue, IError? error)
	{
		if (!IsComplete)
		{
			Complete(returnValue, error);
		}
	}
}

public record ExecutedStepWithContext(ExecutedStep Step, CallStackFrame Frame);

public class CompressedStepGroup
{
	public ExecutedStep Step { get; }
	public CallStackFrame Frame { get; }
	public int RepeatCount { get; private set; } = 1;
	public TimeSpan TotalDuration { get; private set; }

	public CompressedStepGroup(ExecutedStep step, CallStackFrame frame)
	{
		Step = step;
		Frame = frame;
		TotalDuration = step.Duration;
	}

	public void Add(ExecutedStep step)
	{
		RepeatCount++;
		TotalDuration += step.Duration;
	}

	public bool IsSameStep(ExecutedStep other, CallStackFrame otherFrame)
	{
		return Frame.Goal.RelativeGoalPath == otherFrame.Goal.RelativeGoalPath
			&& Step.Step.RelativePrPath == other.Step.RelativePrPath;
	}
}

public enum ExecutionPhase
{
	None,
	ExecutingGoal,
	ExecutingStep
}