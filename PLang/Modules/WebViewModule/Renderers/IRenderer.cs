using Newtonsoft.Json.Linq;

namespace PLang.Modules.WebViewModule.Renderers
{
	// The contract between the webview module and the engine that draws web content. A screen is one window showing the
	// app's own page; a view is web content drawn inside an element of that page. The engine renders and reports events,
	// what to do about them (tabs, address bar, history, permissions, downloads) is decided by the app's goals.
	// Nothing here names an engine, so another one is another implementation of IRenderer.

	/// <summary>PageFile is the screen's page, served with the files in its folder. DataFolder holds what the engine keeps.</summary>
	public record ScreenSettings(string PageFile, string DataFolder, bool FullScreen, int Width, int Height, string? BrowserPath, string? RunAsUser,
		string? WindowClass = null, string? Title = null, string? IconFile = null, IReadOnlyList<string>? BrowserArguments = null);

	public record ViewState(string Name, string? Url, string? Title, bool CanGoBack, bool CanGoForward, string? Error);

	/// <summary>A page asks for a window of its own. It waits until it is opened in a view or refused.</summary>
	public record NewWindow(string Id, string View, string Url);

	/// <summary>
	/// A page asks for something and waits for the answer. Kind is a permission (media, geolocation, download, ...) or a
	/// dialog (alert, confirm, prompt).
	/// </summary>
	public record ViewRequest(string Id, string View, string Kind, string? Url, string? Text);

	/// <summary>A finished download. Path is the file, which the app moves where it wants it.</summary>
	public record Download(string View, string FileName, string Url, string Path);

	public abstract record RendererEvent;
	/// <summary>The screen's own page sent a message. Web content in a view cannot raise this.</summary>
	public sealed record ScreenMessage(JToken? Data) : RendererEvent;
	public sealed record ViewNavigated(ViewState View) : RendererEvent;
	public sealed record ViewLoaded(ViewState View) : RendererEvent;
	public sealed record ViewClosed(ViewState View) : RendererEvent;
	public sealed record WindowRequested(NewWindow Window) : RendererEvent;
	public sealed record AskRequested(ViewRequest Request) : RendererEvent;
	public sealed record DownloadFinished(Download Download) : RendererEvent;

	/// <summary>
	/// A part of a recording of the camera and/or microphone. Data is base64, Index counts from 0, and the parts in order are the
	/// recording. The part that ends it has no data.
	/// </summary>
	public record RecordingChunk(string Kind, string MimeType, long Index, string Data, bool IsLast = false);
	public sealed record Recorded(RecordingChunk Chunk) : RendererEvent;
	public sealed record ScreenClosed : RendererEvent;

	/// <summary>An engine failure the app developer can act on.</summary>
	public class RendererException : Exception
	{
		public RendererException(string message) : base(message) { }
	}

	public interface IRenderer : IAsyncDisposable
	{
		/// <summary>Raised on the engine's own thread, a handler must not block.</summary>
		event Action<RendererEvent>? Event;

		Task OpenScreen(ScreenSettings settings);
		/// <summary>
		/// Draws a view inside the element of the screen's page. Views with the same profile share cookies and storage, kept
		/// between runs; without a profile nothing is kept. fromWindow is the Id of a NewWindow the view is to be.
		/// </summary>
		Task OpenView(string view, string element, string? url, string? profile, string? fromWindow);
		Task Navigate(string view, string url);
		Task Back(string view);
		Task Forward(string view);
		Task Reload(string view);
		Task Stop(string view);
		/// <summary>Keyboard, mouse and input methods go to what has focus, this gives it to a view.</summary>
		Task Focus(string view);
		/// <summary>Writes text into the focused field of the view, as an input method would.</summary>
		Task Type(string view, string text);
		/// <summary>Runs script in a view, or in the screen's page when view is null, and returns its value.</summary>
		Task<JToken?> Run(string? view, string script);
		Task Answer(string requestId, bool allow, string? text);
		/// <summary>Records the camera, the microphone or both (kind camera|microphone|both); a chunk of it is raised every chunkMilliseconds.</summary>
		Task StartRecording(string kind, int chunkMilliseconds);
		Task StopRecording();
		/// <summary>A png of what the screen shows, views included: all of it, or only a view or an element of the screen's page.</summary>
		Task<byte[]> Screenshot(string? view, string? element);
		Task<List<ViewState>> ListViews();
		Task ClearData(string view);
		Task CloseView(string view);
		Task Close();
	}
}
