using Newtonsoft.Json.Linq;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Models;
using PLang.Modules.WebViewModule.Renderers;
using PLang.Modules.WebViewModule.Renderers.Chromium;
using PLang.Runtime;
using System.ComponentModel;

namespace PLang.Modules.WebViewModule
{
	[Description("The app's own screen: a window showing the app's html page, with web views (a browser inside the page, e.g. the tabs of a browser app) drawn inside elements of that page. Use for `open screen`, for any step about a view or tab on the screen, for the page's messages and for running script on the screen. Not for automating or scraping a website in a browser (WebCrawlerModule), and not for answering web requests (webserver)")]
	[PLang.Attributes.Effect(PLang.Attributes.Effects.External)]
	public sealed class Program : BaseProgram
	{
		private readonly ProgramFactory programFactory;

		private const string ScreenKey = "WebViewScreen";
		private static readonly SemaphoreSlim opening = new(1, 1);

		public Program(ProgramFactory programFactory) : base()
		{
			this.programFactory = programFactory;
		}

		[Description("Opens the app's screen: a window showing the html file at page, e.g. \"ui/screen.html\", with the files in its folder. Scripts must be in files of their own, inline scripts do not run. The page calls window.plang.send(value) and the goal in onMessage gets it as %!message%. width and height are the window's size, fullScreen covers the display. runAsUser is the system user the browser runs as, needed when the app runs as root: 'run as user \"web\"'. dataFolder holds what the browser keeps between runs. browserPath is the Chromium program to use, empty for the machine's own. windowClass is the class the window manager and the taskbar know the window by (X11 WM_CLASS, Wayland app id), e.g. 'window class \"plangos\"'. title is the window's name, used until the page has a <title>; icon is a png file, the window's icon. browserArguments are command line switches added to the browser's own, e.g. ['--disable-gpu']. The app keeps running until the window is closed, then onClose is called. Returns the screen (Page, IsOpen), which later steps can name: take a screenshot of it, run script on it, list its views, close it")]
		[PLang.Attributes.Example("open screen \"ui/screen.html\", write to %!app.desktop%", "page=\"ui/screen.html\", ReturnValues = %!app.desktop%")]
		[PLang.Attributes.Example("open screen \"ui/screen.html\", full screen, run as user \"web\", on message call goal PageMessage, on close call goal ScreenClosed", "page=\"ui/screen.html\", fullScreen=true, runAsUser=\"web\", onMessage=PageMessage, onClose=ScreenClosed")]
		[PLang.Attributes.Example("open screen \"ui/screen.html\", browser arguments [\"--disable-gpu\"]", "page=\"ui/screen.html\", browserArguments=[\"--disable-gpu\"]")]
		[PLang.Attributes.Example("open screen \"ui/screen.html\", window class \"plangos\", title \"plangOS\", icon \"ui/icon.png\"", "page=\"ui/screen.html\", windowClass=\"plangos\", title=\"plangOS\", icon=\"ui/icon.png\"")]
		public async Task<(AppScreen? Screen, IError? Error)> OpenScreen(string page, bool fullScreen = false, int width = 0, int height = 0,
			GoalToCallInfo? onMessage = null, GoalToCallInfo? onClose = null, string? runAsUser = null, string dataFolder = "/.screen", string? browserPath = null,
			string? windowClass = null, string? title = null, string? icon = null, List<string>? browserArguments = null)
		{
			await opening.WaitAsync();
			try
			{
				var open = CurrentScreen();
				if (open != null) return (new AppScreen(open), null);

				var pageFile = Path.GetFullPath(fileSystem.ValidatePath(GetPath(page)));
				if (!fileSystem.File.Exists(pageFile)) return (null, new ProgramError($"There is no file {page} ({pageFile})", goalStep, function, Key: "FileNotFound", StatusCode: 404));

				string? iconFile = null;
				if (!string.IsNullOrEmpty(icon))
				{
					iconFile = Path.GetFullPath(fileSystem.ValidatePath(GetPath(icon)));
					if (!fileSystem.File.Exists(iconFile)) return (null, new ProgramError($"There is no file {icon} ({iconFile})", goalStep, function, Key: "FileNotFound", StatusCode: 404));
				}

				var data = Path.GetFullPath(fileSystem.ValidatePath(GetPath(dataFolder)));
				fileSystem.Directory.CreateDirectory(data);

				var root = IncomingCall.RootEngine(engine);
				var screen = new Screen(new ChromiumRenderer(fileSystem, logger), new ScreenGoals(Event(onMessage), Event(onClose)), root.KeepAliveRegistry, logger) { Page = page };
				try
				{
					var executable = string.IsNullOrEmpty(browserPath) ? null : Path.GetFullPath(GetPath(browserPath));
					await screen.Renderer.OpenScreen(new ScreenSettings(pageFile, data, fullScreen, width, height, executable, runAsUser, windowClass, title, iconFile, browserArguments));
				}
				catch (Exception ex)
				{
					await screen.Renderer.DisposeAsync();
					if (ex is not (RendererException or TimeoutException)) throw;
					return (null, new ProgramError(ex.Message, goalStep, function, Key: "ScreenNotOpened"));
				}

				root.KeepAliveRegistry.Add(Screen.KeepAliveKind, page, screen);
				root.GetAppContext().AddOrReplace(ScreenKey, screen);
				return (new AppScreen(screen), null);
			}
			finally
			{
				opening.Release();
			}
		}

		[Description("Opens a web view named name inside the element of the screen's page found by the css selector element, and loads url. The view fills the element. Views with the same profile share cookies and storage, kept between runs, without a profile nothing is kept. newWindow is %!window% from onNewWindow, the view then is that window. The goals get %!view% (Name, Url, Title, CanGoBack, CanGoForward, Error). onNavigate: the address changed. onLoad: the page has loaded, or failed (%!view.Error%). onNewWindow: the page asks for a new window, %!window% (Id, View, Url), refused without the goal. onRequest: the page asks for a permission or shows a dialog, %!request% (View, Kind, Url, Text), refused without the goal. onDownload: a file has been downloaded, %!download% (View, FileName, Url, Path), downloads are refused without the goal")]
		[PLang.Attributes.Example("open view \"tab1\" in \"#web\", url https://mbl.is, profile \"web\", on navigate call goal Navigated, on download call goal Downloaded", "name=\"tab1\", element=\"#web\", url=\"https://mbl.is\", profile=\"web\", onNavigate=Navigated, onDownload=Downloaded")]
		[PLang.Attributes.Example("open view %tab% in \"#%tab%\" from %!window%", "name=\"%tab%\", element=\"#%tab%\", newWindow=\"%!window%\"")]
		public async Task<IError?> OpenView(string name, string element, string? url = null, string? profile = null, object? newWindow = null,
			GoalToCallInfo? onNavigate = null, GoalToCallInfo? onLoad = null, GoalToCallInfo? onNewWindow = null,
			GoalToCallInfo? onRequest = null, GoalToCallInfo? onDownload = null, GoalToCallInfo? onClose = null)
		{
			if (string.IsNullOrWhiteSpace(name)) return new ProgramError("A view needs a name", goalStep, function);

			var fromWindow = (newWindow as NewWindow)?.Id ?? newWindow?.ToString();
			return await OnScreen(screen =>
			{
				screen.SetViewGoals(name, new ViewGoals(Event(onNavigate), Event(onLoad), Event(onNewWindow), Event(onRequest), Event(onDownload), Event(onClose)));
				return screen.Renderer.OpenView(name, element, Address(url), profile, string.IsNullOrEmpty(fromWindow) ? null : fromWindow);
			});
		}

		[Description("Loads url in the view named view")]
		public Task<IError?> NavigateView(string view, string url) => OnScreen(s => s.Renderer.Navigate(view, Address(url)!));

		[Description("Goes back one page in the view's history")]
		public Task<IError?> ViewBack(string view) => OnScreen(s => s.Renderer.Back(view));

		[Description("Goes forward one page in the view's history")]
		public Task<IError?> ViewForward(string view) => OnScreen(s => s.Renderer.Forward(view));

		public Task<IError?> ReloadView(string view) => OnScreen(s => s.Renderer.Reload(view));

		[Description("Stops the loading of the view")]
		public Task<IError?> StopView(string view) => OnScreen(s => s.Renderer.Stop(view));

		[Description("Gives the view the keyboard")]
		public Task<IError?> FocusView(string view) => OnScreen(s => s.Renderer.Focus(view));

		[Description("Types text into the field that has focus in the view")]
		public Task<IError?> TypeIntoView(string view, string text) => OnScreen(s => s.Renderer.Type(view, text));

		[Description("Closes the view, tab")]
		public Task<IError?> CloseView(string view) => OnScreen(s => s.Renderer.CloseView(view));

		[Description("Deletes the cookies, cache and storage of the view's profile")]
		public Task<IError?> ClearViewData(string view) => OnScreen(s => s.Renderer.ClearData(view));

		[Description("Answers %!request% of onRequest, or refuses %!window% of onNewWindow. allow=true|false. text is the answer to a prompt dialog")]
		[PLang.Attributes.Example("allow %!request%", "request=\"%!request%\", allow=true")]
		[PLang.Attributes.Example("refuse %!window%", "request=\"%!window%\", allow=false")]
		public async Task<IError?> AnswerView(object request, bool allow, string? text = null)
		{
			var id = request switch
			{
				ViewRequest r => r.Id,
				NewWindow w => w.Id,
				_ => request?.ToString()
			};
			if (string.IsNullOrEmpty(id)) return new ProgramError("There is no request to answer. %!request% is one, in the goal of `on request call X`", goalStep, function);

			return await OnScreen(s => s.Renderer.Answer(id, allow, text));
		}

		[Description("Runs javascript on the screen's page, or inside the view named view, and returns what it returns. e.g. 'run script \"document.title\" in view \"tab1\", write to %title%', 'run script \"showChat()\" on the screen'")]
		public async Task<(object? Result, IError? Error)> RunScreenScript(string script, string? view = null,
			[Description("The screen `open screen` wrote, e.g. %!app.desktop%. null for the app's screen")] object? screen = null)
		{
			JToken? result = null;
			var error = await OnScreen(async s => result = await s.Renderer.Run(string.IsNullOrEmpty(view) ? null : view, script), screen);
			return (result is JValue value ? value.Value : result, error);
		}

		[Description("The views open on the screen, each with Name, Url, Title, CanGoBack and CanGoForward, as %!view%")]
		[PLang.Attributes.Example("list views of %!app.desktop%, write to %views%", "screen=\"%!app.desktop%\", ReturnValues = %views%")]
		public async Task<(List<ViewState>? Views, IError? Error)> ListViews(
			[Description("The screen `open screen` wrote, e.g. %!app.desktop%. null for the app's screen")] object? screen = null)
		{
			List<ViewState>? views = null;
			var error = await OnScreen(async s => views = await s.Renderer.ListViews(), screen);
			return (views, error);
		}

		[Description("Records the machine's camera, microphone or both (kind: camera, microphone or both) and streams it to the goal in onChunk, a part every chunkMilliseconds (default 250). The goal gets %!chunk%: Kind, MimeType, Index (from 0), Data (base64) and IsLast (the end, with no data); the parts in order make the file (webm). The recording runs until `stop recording`, or the screen closes. The first use asks the person for the device through the browser, the screen's page is allowed by the app")]
		[PLang.Attributes.Example("start recording microphone, on chunk call goal Heard", "kind=\"microphone\", onChunk=Heard")]
		[PLang.Attributes.Example("start recording camera and microphone, every 500 ms, on chunk call goal Frame", "kind=\"both\", chunkMilliseconds=500, onChunk=Frame")]
		public async Task<IError?> StartRecording(string kind = "both", GoalToCallInfo? onChunk = null, int chunkMilliseconds = 250)
		{
			kind = kind.Trim().ToLowerInvariant();
			if (kind is not ("camera" or "microphone" or "both")) return new ProgramError($"The kind of recording is camera, microphone or both, not '{kind}'", goalStep, function, Key: "InvalidRecordingKind");
			if (onChunk == null) return new ProgramError("A recording needs a goal that takes the chunks, e.g. `start recording microphone, on chunk call goal Heard`", goalStep, function, Key: "NoChunkGoal");
			if (chunkMilliseconds < 20) return new ProgramError("A chunk is at least 20 milliseconds", goalStep, function, Key: "InvalidChunkSize");

			return await OnScreen(screen =>
			{
				screen.SetChunkGoal(Event(onChunk));
				return screen.Renderer.StartRecording(kind, chunkMilliseconds);
			});
		}

		[Description("Stops the recording of the camera and microphone. The goal of the recording gets a last chunk (IsLast)")]
		public Task<IError?> StopRecording() => OnScreen(s => s.Renderer.StopRecording());

		[Description("Takes a screenshot of the screen, what its views show included, and returns it as png bytes. view: only that view. element: only that element of the screen's page (css selector)")]
		[PLang.Attributes.Example("take screenshot of the screen, write to %png%", "")]
		[PLang.Attributes.Example("take screenshot of element \"#w-bot\" on the screen, write to %png%", "element=\"#w-bot\"")]
		[PLang.Attributes.Example("take screenshot of view \"a\", write to %png%", "view=\"a\"")]
		[PLang.Attributes.Example("take screenshot of %!app.desktop%, write to %png%", "screen=\"%!app.desktop%\"")]
		public async Task<(byte[]? Png, IError? Error)> TakeScreenshot(string? view = null, string? element = null,
			[Description("The screen `open screen` wrote, e.g. %!app.desktop%. null for the app's screen")] object? screen = null)
		{
			if (!string.IsNullOrEmpty(view) && !string.IsNullOrEmpty(element)) return (null, new ProgramError("A screenshot is of a view or of an element, not both", goalStep, function, Key: "InvalidScreenshot"));

			byte[]? png = null;
			var error = await OnScreen(async s => png = await s.Renderer.Screenshot(string.IsNullOrEmpty(view) ? null : view, string.IsNullOrEmpty(element) ? null : element), screen);
			return (png, error);
		}

		[Description("Closes the app's screen and its views")]
		public async Task<IError?> CloseScreen([Description("The screen `open screen` wrote, e.g. %!app.desktop%. null for the app's screen")] object? screen = null)
		{
			var target = screen is AppScreen handle ? handle.Screen : screen == null ? CurrentScreen() : null;
			if (target == null && screen != null) return NotAScreen();
			if (target != null && !target.IsClosed) await target.Close();
			return null;
		}

		private ProgramError NotAScreen() => new("That is not a screen. A screen is what `open screen ..., write to %screen%` wrote", goalStep, function, Key: "NotAScreen");

		private Screen? CurrentScreen()
		{
			var screen = IncomingCall.RootEngine(engine).GetAppContext().GetOrDefault<Screen>(ScreenKey);
			return screen == null || screen.IsClosed ? null : screen;
		}

		private EventGoal? Event(GoalToCallInfo? goal)
		{
			return goal == null ? null : new EventGoal(goal, programFactory.GetProgram<CallGoalModule.Program>(goalStep));
		}

		private async Task<IError?> OnScreen(Func<Screen, Task> action, object? named = null)
		{
			if (named != null && named is not AppScreen) return NotAScreen();
			var screen = named is AppScreen handle ? (handle.IsOpen ? handle.Screen : null) : CurrentScreen();
			if (screen == null) return new ProgramError("The screen is not open", goalStep, function, Key: "NoScreen", FixSuggestion: "Open it first, e.g. `- open screen \"ui/screen.html\"`");

			try
			{
				await action(screen);
				return null;
			}
			catch (RendererException ex)
			{
				return new ProgramError(ex.Message, goalStep, function, Key: "ScreenError");
			}
		}

		// An address without a scheme ("example.com/x") is a web address.
		private static string? Address(string? url)
		{
			if (string.IsNullOrWhiteSpace(url)) return null;
			if (url.Contains("://") || url.StartsWith("data:", StringComparison.OrdinalIgnoreCase) || url.StartsWith("about:", StringComparison.OrdinalIgnoreCase)) return url;
			return "https://" + url;
		}
	}
}
