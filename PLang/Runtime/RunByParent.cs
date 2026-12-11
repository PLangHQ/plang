using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Modules.TerminalModule;
using PLang.Services.OutputStream.Messages;
using PLang.Services.OutputStream.Sinks;
using System.Threading.Channels;

namespace PLang.Runtime
{
	/// <summary>
	/// The state of an app that another app started with `run app`. It has its own root folder and .db, and the app that
	/// started it answers its questions and gives its access: what it is given lives in memory only, and grants stored in
	/// its own .db count for nothing, since it can write them itself.
	/// </summary>
	public static class RunByParent
	{
		public const string EnvironmentVariable = "PLANG_RUN_APP";
		/// <summary>The call that carries a question to the app that started this one; no goal can have this name.</summary>
		public const string InputGoal = "!input";
		private const int AnswerTimeoutInSeconds = 24 * 60 * 60;

		public static bool IsChild { get; } = ReadMarker();

		// Removed once read, so a program this app starts does not take itself for one started with `run app`.
		private static bool ReadMarker()
		{
			var marker = System.Environment.GetEnvironmentVariable(EnvironmentVariable);
			if (marker == null) return false;
			System.Environment.SetEnvironmentVariable(EnvironmentVariable, null);
			return marker == "1";
		}

		/// <summary>The lines the app that started this one writes to it, until a goal takes them.</summary>
		public static Channel<string> Messages { get; } = Channel.CreateBounded<string>(new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOldest });

		private static readonly TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);

		/// <summary>Done once the setup goals and the Start goal have run; calls from the parent wait for it.</summary>
		public static Task Started => started.Task;

		public static void SetStarted() => started.TrySetResult();

		/// <summary>Output goes where it went; a question goes to the app that started this one.</summary>
		public sealed class Sink(IOutputSink console, ProcessChannel parent) : IOutputSink
		{
			public string Id => console.Id;
			public bool IsStateful => true;

			public Task<IError?> SendAsync(OutMessage message, CancellationToken ct = default) => console.SendAsync(message, ct);

			public async Task<(object? result, IError? error)> AskAsync(AskMessage message, CancellationToken ct = default)
			{
				var (answer, error) = await parent.Call(InputGoal, new() { ["question"] = message.Content }, AnswerTimeoutInSeconds, null, null);
				if (error != null) return (null, error);
				if (answer == null) return (null, new ProgramError($"The app that started this one gave no answer to: {message.Content}", Key: "CannotAsk"));
				return (answer, null);
			}
		}
	}
}
