namespace PLang.Building
{
	/// <summary>
	/// Steps are built in parallel and share one context: one call stack, one memory stack. Every goal the builder
	/// runs while doing so (a question to the user, a builder event) goes through here, one at a time. Two at once
	/// put their frames on the same call stack, and an `if` in one then enabled its steps on the other's frame, so
	/// they were skipped without an error.
	/// </summary>
	public static class BuilderGoals
	{
		private static readonly SemaphoreSlim root = new(1, 1);
		// Work that builds goals itself (an event running `build plang code`) gets a gate of its own for what runs
		// inside it: those take turns with each other and do not wait for the one they are part of.
		private static readonly AsyncLocal<SemaphoreSlim?> inner = new();

		public static async Task<T> OneAtATime<T>(Func<Task<T>> work)
		{
			var gate = inner.Value ?? root;
			await gate.WaitAsync();
			try
			{
				// Set in this async method, so it is seen by the work and not by the caller.
				inner.Value = new SemaphoreSlim(1, 1);
				return await work();
			}
			finally
			{
				gate.Release();
			}
		}
	}
}
