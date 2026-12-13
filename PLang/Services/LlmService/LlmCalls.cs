using PLang.Interfaces;
using PLang.Models;
using PLang.Utils;

namespace PLang.Services.LlmService
{
	/// <summary>
	/// Tells the app's `after each llm call` events what a call used. The llm services and the decider report here; the
	/// event runtime, which can run goals, listens.
	/// </summary>
	public static class LlmCalls
	{
		private const string ListenerKey = "!LlmCallListener";

		// set while the event runs, so an llm call its goals make does not run it again
		private static readonly AsyncLocal<bool> raising = new();

		public static void Listen(PLangAppContext context, Func<LlmCallUsage, Task> listener)
		{
			context.AddOrReplace(ListenerKey, listener);
		}

		/// <summary>A call that was answered. An answer read from the cache is no call.</summary>
		public static async Task Made(PLangAppContext context, string rootDirectory, string? model, LlmUsage? usage, bool decider = false)
		{
			if (raising.Value || !context.TryGetValue(ListenerKey, out var value) || value is not Func<LlmCallUsage, Task> listener) return;

			var module = decider ? "decider" : AppContext.TryGetSwitch("Builder", out bool isBuilder) && isBuilder ? "build" : "llm";
			raising.Value = true;
			try
			{
				await listener(new LlmCallUsage(model ?? "", usage?.InputTokens ?? 0, usage?.OutputTokens ?? 0, false,
					usage?.CachedTokens ?? 0, module, usage?.Cost, rootDirectory));
			}
			finally
			{
				raising.Value = false;
			}
		}
	}
}
