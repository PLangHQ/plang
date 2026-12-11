using Microsoft.Extensions.Logging;
using Microsoft.Playwright;
using UglyToad.PdfPig.Content;

namespace PLang.Modules.WebCrawlerModule.Models
{
	public class BrowserInstance
	{
		private bool disposed;
		int currentPageIndex = 0;

		// Starting a browser costs seconds, so the instance stays open across goals and is not
		// closed when the goal that started it ends. What closes it is an explicit close browser
		// step, or this: every use stamps LastUsed and a timer closes the browser once it has sat
		// unused for IdleTimeout, so a chat that opened one and forgot it does not hold a chromium
		// in memory for the life of the process.
		private readonly Timer idleTimer;
		public TimeSpan IdleTimeout { get; private set; }
		public DateTime LastUsed { get; private set; } = DateTime.UtcNow;

		/// <summary>Gets every file a page of the browser downloads, also from tabs the user or a site opens.</summary>
		public Func<IDownload, Task>? OnDownload { get; set; }

		private Func<Task>? onClosed;
		private int closeSeen;

		private readonly ILogger? logger;

		public BrowserInstance(IPlaywright playwright, IBrowserContext browser, TimeSpan? idleTimeout = null, ILogger? logger = null)
		{
			this.logger = logger;
			Playwright = playwright;
			this.Browser = browser;
			RouteAsyncByUrl = new();
			IdleTimeout = idleTimeout ?? TimeSpan.FromMinutes(10);
			idleTimer = new Timer(CloseIfIdle, null, IdleTimeout, Timeout.InfiniteTimeSpan);

			foreach (var page in browser.Pages) Watch(page);
			browser.Page += (_, page) => Watch(page);
			browser.Close += (_, _) => Closed();
		}

		private void Watch(IPage page)
		{
			page.Download += (_, download) => _ = OnDownload?.Invoke(download);
			// A browser started without a profile folder stays running when its last window is closed.
			page.Close += (_, _) =>
			{
				if (onClosed != null && Browser.Pages.Count == 0) Closed();
			};
		}

		/// <summary>The browser stays open however long it is unused, and whenClosed runs once when it has closed.</summary>
		public void KeepUntilClosed(Func<Task> whenClosed)
		{
			onClosed = whenClosed;
			IdleTimeout = Timeout.InfiniteTimeSpan;
			if (!disposed) idleTimer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
		}

		private void Closed()
		{
			var whenClosed = onClosed;
			if (whenClosed == null || Interlocked.Exchange(ref closeSeen, 1) == 1) return;

			// Not on Playwright's event thread, which closing the rest of the browser needs.
			_ = Task.Run(async () =>
			{
				try
				{
					await Dispose();
				}
				finally
				{
					await whenClosed();
				}
			});
		}
		public IPlaywright Playwright { get; set; }
		public IBrowserContext Browser { get; set; }
		public bool IsDisposed => disposed;

		public void Touch()
		{
			LastUsed = DateTime.UtcNow;
			if (!disposed) idleTimer.Change(IdleTimeout, Timeout.InfiniteTimeSpan);
		}

		private void CloseIfIdle(object? state)
		{
			if (disposed || IdleTimeout == Timeout.InfiniteTimeSpan) return;
			if (DateTime.UtcNow - LastUsed < IdleTimeout)
			{
				idleTimer.Change(IdleTimeout - (DateTime.UtcNow - LastUsed), Timeout.InfiniteTimeSpan);
				return;
			}
			Dispose().GetAwaiter().GetResult();
		}

		public async Task<IPage> GetCurrentPage(int idx = -1)
		{
			if (idx == -1) idx = currentPageIndex;

			if (idx > Browser.Pages.Count - 1)
			{
				idx = Browser.Pages.Count - 1;
			}

			if (idx == -1 && Browser.Pages.Count > 0)
			{
				idx = 0;
			}

			if (idx == -1)
			{
				currentPageIndex = 0;
				return await Browser.NewPageAsync();

			}

			currentPageIndex = idx;
			return Browser.Pages[idx];



		}

		public Dictionary<string, RouteAsync> RouteAsyncByUrl { get; set; }

		public async Task Dispose()
		{
			if (this.disposed)
			{
				return;
			}

			this.disposed = true;
			idleTimer.Dispose();
			try
			{
				// A browser whose last window a person closed does not always answer.
				await Browser.DisposeAsync().AsTask().WaitAsync(CloseTimeout);
			}
			catch (Exception ex)
			{
				logger?.LogWarning(ex, "The browser did not close cleanly, its process is ended");
			}
			finally
			{
				// Ends the browser process too.
				Playwright.Dispose();
			}
		}

		private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(10);

		protected virtual void ThrowIfDisposed()
		{
			if (this.disposed)
			{
				throw new ObjectDisposedException(this.GetType().FullName);
			}
		}
	}

	// possible to extend this RouteAsync, e.g. modify body
	public record RouteAsync(List<string> HeadersToRemove);
}
