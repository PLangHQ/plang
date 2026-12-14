using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Modules.TerminalModule;
using PLang.Services.OutputStream.Messages;
using PLang.Services.OutputStream.Sinks;
using System.Threading.Channels;

namespace PLang.Runtime
{
	/// <summary>
	/// What an app that another app started with `run app` has of its own: it has its own root folder and .db, and the
	/// app that started it answers its questions and gives its access. What it is given lives in memory only, and grants
	/// stored in its own .db count for nothing, since it can write them itself.
	/// One per app: the app is a process of its own (Process) or runs inside the process of the app that started it.
	/// </summary>
	public sealed class RunByParentState
	{
		/// <summary>The folders of the app that started this one and of those above it. null in an app no other app runs inside.</summary>
		public IReadOnlyList<string>? ParentAppRoots { get; set; }

		/// <summary>The call that carries a question to the app that started this one; no goal can have this name.</summary>
		public const string InputGoal = "!input";

		/// <summary>The state of an app that no other app started: the process's own app.</summary>
		public static RunByParentState Process { get; } = new(false);

		public RunByParentState(bool isChild)
		{
			IsChild = isChild;
		}

		/// <summary>The app was started with `run app`.</summary>
		public bool IsChild { get; }

		/// <summary>Writes a line of the conversation to the app that started this one, which has it in its own process. Null: the app talks over stdio.</summary>
		public Func<string, Task>? SendToParent { get; set; }

		/// <summary>Done when the channel to the app that started this one is open: what that app wrote before it waits.</summary>
		public TaskCompletionSource ChannelOpened { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

		/// <summary>The lines the app that started this one writes to it, until a goal takes them.</summary>
		public Channel<string> Messages { get; } = Channel.CreateBounded<string>(new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOldest });

		private readonly TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);

		/// <summary>Done once the setup goals and the Start goal have run; calls from the parent wait for it.</summary>
		public Task Started => started.Task;

		public void SetStarted() => started.TrySetResult();

		/// <summary>The conversation with the app on the other side: the app that started this one, or the one that listens on stdio.</summary>
		public volatile ProcessChannel? ParentChannel;

		/// <summary>One goal takes the lines of Messages, one at a time and in the order they came.</summary>
		public int TakingMessages;

		/// <summary>The calls of the parent are taken and its questions go to it. Done once.</summary>
		public int Listening;
	}

	/// <summary>Output goes where it went; a question goes to the app that started this one.</summary>
	public sealed class RunByParentSink(IOutputSink console, ProcessChannel parent) : IOutputSink
	{
		private const int AnswerTimeoutInSeconds = 24 * 60 * 60;

		public string Id => console.Id;
		public bool IsStateful => true;

		public Task<IError?> SendAsync(OutMessage message, CancellationToken ct = default) => console.SendAsync(message, ct);

		public async Task<(object? result, IError? error)> AskAsync(AskMessage message, CancellationToken ct = default)
		{
			var (answer, error) = await parent.Call(RunByParentState.InputGoal, new() { ["question"] = message.Content }, AnswerTimeoutInSeconds, null, null);
			if (error != null) return (null, error);
			if (answer == null) return (null, new ProgramError($"The app that started this one gave no answer to: {message.Content}", Key: "CannotAsk"));
			return (answer, null);
		}
	}
}
