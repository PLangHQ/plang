using Microsoft.Extensions.Logging;
using PLang.Models;
using PLang.Modules.WebViewModule.Renderers;
using PLang.Runtime;
using System.Collections.Concurrent;
using System.Threading.Channels;

namespace PLang.Modules.WebViewModule
{
	/// <summary>A goal an event calls, with the way to call it from the step that named it.</summary>
	public record EventGoal(GoalToCallInfo Goal, CallGoalModule.Program Caller);

	public record ScreenGoals(EventGoal? OnMessage, EventGoal? OnClose);

	public record ViewGoals(EventGoal? OnNavigate, EventGoal? OnLoad, EventGoal? OnNewWindow, EventGoal? OnRequest, EventGoal? OnDownload, EventGoal? OnClose);

	// The app's one screen: the engine that draws it and which goals its events call. It lives in the root engine, so every
	// goal, event goals too, works on the same one.
	public sealed class Screen : IDisposable
	{
		private readonly ILogger logger;
		private readonly ScreenGoals goals;
		private readonly KeepAliveRegistry registry;
		private readonly ConcurrentDictionary<string, ViewGoals> views = new();
		private int closed;

		internal const string KeepAliveKind = "Screen";

		public IRenderer Renderer { get; }
		/// <summary>The page the screen was opened with, as the step named it.</summary>
		public string Page { get; init; } = "";
		public bool IsClosed => closed == 1;

		public Screen(IRenderer renderer, ScreenGoals goals, KeepAliveRegistry registry, ILogger logger)
		{
			Renderer = renderer;
			this.goals = goals;
			this.registry = registry;
			this.logger = logger;
			renderer.Event += e =>
			{
				// The chunks of a recording are handled one at a time, in the order they came: a goal that joins them needs that.
				if (e is Recorded recorded) chunks.Writer.TryWrite(recorded.Chunk);
				else _ = Task.Run(() => Handle(e));
			};
			_ = Task.Run(RunChunks);
		}

		private readonly Channel<RecordingChunk> chunks = Channel.CreateUnbounded<RecordingChunk>(new UnboundedChannelOptions { SingleReader = true });
		private EventGoal? onChunk;

		/// <summary>The goal the chunks of a recording go to. %!chunk% is the RecordingChunk: Kind, MimeType, Index, Data (base64), IsLast.</summary>
		public void SetChunkGoal(EventGoal? goal) => onChunk = goal;

		private async Task RunChunks()
		{
			await foreach (var chunk in chunks.Reader.ReadAllAsync())
			{
				try
				{
					await Run(onChunk, new() { ["!chunk"] = chunk });
				}
				catch (Exception ex)
				{
					logger.LogError(ex, "The screen could not handle a chunk of the recording");
				}
			}
		}

		public void SetViewGoals(string view, ViewGoals viewGoals) => views[view] = viewGoals;

		private ViewGoals? Goals(string view) => views.GetValueOrDefault(view);

		private async Task Handle(RendererEvent raised)
		{
			try
			{
				switch (raised)
				{
					case ScreenMessage e:
						await Run(goals.OnMessage, new() { ["!message"] = e.Data });
						break;
					case ViewNavigated e:
						await Run(Goals(e.View.Name)?.OnNavigate, new() { ["!view"] = e.View });
						break;
					case ViewLoaded e:
						await Run(Goals(e.View.Name)?.OnLoad, new() { ["!view"] = e.View });
						break;
					case ViewClosed e:
						await Run(Goals(e.View.Name)?.OnClose, new() { ["!view"] = e.View });
						break;
					case WindowRequested e:
						var onNewWindow = Goals(e.Window.View)?.OnNewWindow;
						if (onNewWindow == null) await Renderer.Answer(e.Window.Id, false, null);
						else await Run(onNewWindow, new() { ["!window"] = e.Window });
						break;
					case AskRequested e:
						await Handle(e.Request);
						break;
					case DownloadFinished e:
						await Run(Goals(e.Download.View)?.OnDownload, new() { ["!download"] = e.Download });
						break;
					case ScreenClosed:
						await Closed();
						break;
				}
			}
			catch (Exception ex)
			{
				// No step waits for an event, and an exception left on this thread ends the process.
				logger.LogError(ex, "The screen could not handle {Event}", raised.GetType().Name);
			}
		}

		// Everything a page asks for is refused unless the app has a goal that decides.
		private async Task Handle(ViewRequest request)
		{
			var viewGoals = Goals(request.View);
			if (request.Kind == "download")
			{
				await Renderer.Answer(request.Id, viewGoals?.OnDownload != null, null);
			}
			else if (viewGoals?.OnRequest == null)
			{
				await Renderer.Answer(request.Id, false, null);
			}
			else
			{
				await Run(viewGoals.OnRequest, new() { ["!request"] = request });
			}
		}

		private async Task Run(EventGoal? goal, Dictionary<string, object?> values)
		{
			if (goal == null) return;

			// An event fires many times, and several at once, so each call gets its own copy of the parameters.
			var parameters = new Dictionary<string, object?>(goal.Goal.Parameters);
			foreach (var value in values) parameters[value.Key] = value.Value;

			var call = new GoalToCallInfo(goal.Goal.Name, parameters) { Path = goal.Goal.Path };
			var error = await goal.Caller.RunEventGoal(call);
			if (error != null)
			{
				logger.LogError("Screen event goal {Goal} failed, {Key}: {Message}\n{Error}", goal.Goal.Name, error.Key, error.Message, error.ToString());
			}
		}

		public async Task Close()
		{
			await Renderer.Close();
			await Closed();
		}

		private async Task Closed()
		{
			if (Interlocked.Exchange(ref closed, 1) == 1) return;

			try
			{
				await Run(goals.OnClose, new());
			}
			finally
			{
				registry.Remove(this, KeepAliveKind, dispose: false);
			}
		}

		public void Dispose()
		{
			chunks.Writer.TryComplete();
			Renderer.DisposeAsync().AsTask().GetAwaiter().GetResult();
		}
	}
}
