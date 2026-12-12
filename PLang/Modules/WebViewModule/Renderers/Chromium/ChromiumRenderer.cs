using Microsoft.Extensions.Logging;
using Microsoft.Playwright;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PLang.Interfaces;
using SkiaSharp;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace PLang.Modules.WebViewModule.Renderers.Chromium
{
	/// <summary>
	/// IRenderer with Chromium. The screen's page is installed as an Isolated Web App, in developer mode, and its views are
	/// Controlled Frames: web content in a process of its own, drawn by the browser inside the page's element.
	/// Only the screen's page is attached to. The debugger never attaches to web content by itself, so the runtime has no
	/// path from a view to the app.
	/// </summary>
	internal sealed class ChromiumRenderer : IRenderer
	{
		private const string Binding = "__plangHost";
		private const string SystemChromium = "/usr/bin/chromium";

		private readonly IPLangFileSystem fileSystem;
		private readonly ILogger logger;

		private CdpPipe? browser;
		private ScreenServer? server;
		private readonly CancellationTokenSource iconSetting = new();
		private string session = "";
		private string target = "";
		private string origin = "";
		private string mainFrame = "";
		private readonly ConcurrentDictionary<int, bool> screenContexts = new();
		private TaskCompletionSource pageLoaded = new(TaskCreationOptions.RunContinuationsAsynchronously);
		private readonly ConcurrentDictionary<string, Download> downloads = new();
		private readonly ConcurrentDictionary<string, string> downloadViews = new();
		private string downloadFolder = "";
		private string? lastDownloadView;
		private int closed;

		public event Action<RendererEvent>? Event;

		public ChromiumRenderer(IPLangFileSystem fileSystem, ILogger logger)
		{
			this.fileSystem = fileSystem;
			this.logger = logger;
		}

		// What is kept in the data folder about the screen. The port and the app id are the same on every run, the browser
		// knows the installed app, and with it the views' storage, by them.
		private record Installation(string Id, int Port, string? Look = null);

		/// <summary>What the browser keeps from the install: the app's name and its icon.</summary>
		private string Look(ScreenSettings settings)
		{
			var icon = settings.IconFile == null ? "" : Convert.ToHexString(SHA256.HashData(fileSystem.File.ReadAllBytes(settings.IconFile)));
			return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes((settings.Title ?? "") + "\n" + icon + "\n" + ScreenServer.IconSetVersion)));
		}

		public async Task OpenScreen(ScreenSettings settings)
		{
			if (!OperatingSystem.IsLinux()) throw new RendererException("A screen can be opened on Linux only (also under WSL).");

			var user = string.IsNullOrWhiteSpace(settings.RunAsUser) ? null : settings.RunAsUser.Trim();
			if (user == "root" || user == "0" || (user == null && Environment.IsPrivilegedProcess))
			{
				throw new RendererException("A screen is not opened as root: web content would run without the browser's sandbox. Name another user for the browser, e.g. `run as user \"web\"`.");
			}
			if (user != null && !Environment.IsPrivilegedProcess)
			{
				if (user != Environment.UserName) throw new RendererException($"Only an app running as root can run the browser as the user {user}.");
				user = null;
			}

			var executable = await FindBrowser(settings.BrowserPath);

			// The data folder belongs to the app. The two folders the browser writes in belong to the browser's user, the app
			// trusts nothing in them.
			var profile = Path.Join(settings.DataFolder, "browser");
			downloadFolder = Path.Join(settings.DataFolder, "downloads");
			fileSystem.Directory.CreateDirectory(profile);
			fileSystem.Directory.CreateDirectory(downloadFolder);
			if (user != null)
			{
				await Chown(user, profile, downloadFolder);
				// Whatever the umask of the process: the user passes through the data folder (and the folders of the app
				// above it) to its own two folders, and nobody else gets into them.
				MakeReachable(settings.DataFolder);
				File.SetUnixFileMode(profile, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
				File.SetUnixFileMode(downloadFolder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
			}

			var installation = ReadInstallation(settings.DataFolder);
			// The browser keeps the name and the icon from the install; a changed one is installed again.
			var look = Look(settings);
			bool lookChanged = installation.Look != look;
			if (lookChanged)
			{
				installation = installation with { Look = look };
				fileSystem.File.WriteAllText(Path.Join(settings.DataFolder, "screen.json"), JsonConvert.SerializeObject(installation));
			}
			server = new ScreenServer(fileSystem, settings.PageFile, installation.Port, settings.Title, settings.IconFile);
			var manifestId = $"isolated-app://{installation.Id}/";
			origin = $"isolated-app://{installation.Id}";

			var browserArguments = new List<string>
			{
				"--user-data-dir=" + profile,
				"--remote-debugging-pipe",
				"--enable-features=IsolatedWebApps,IsolatedWebAppDevMode,ControlledFrame",
				"--no-first-run",
				"--no-default-browser-check",
				"--noerrdialogs",
				"--no-startup-window",
				"--password-store=basic",
				// A person is at this browser: pages are not told that a program drives it.
				"--disable-blink-features=AutomationControlled",
				"--ozone-platform-hint=auto"
			};
			// The class the window manager and the taskbar know the window by (WM_CLASS, the Wayland app id).
			if (!string.IsNullOrWhiteSpace(settings.WindowClass)) browserArguments.Add("--class=" + settings.WindowClass.Trim());
			// The app's own, last: Chromium takes the last of two switches with the same name.
			foreach (var argument in settings.BrowserArguments ?? []) browserArguments.Add(argument.Trim());
			browser = new CdpPipe(executable, browserArguments, profile, user);
			browser.Event += (method, parameters, sessionId) =>
			{
				try
				{
					OnBrowserEvent(method, parameters, sessionId);
				}
				catch (Exception ex)
				{
					// This is the thread that reads the browser, it goes on reading.
					logger.LogError(ex, "The browser event {Method} could not be handled", method);
				}
			};
			browser.Closed += OnBrowserGone;

			try
			{
				await browser.Send("Browser.getVersion");
			}
			catch (RendererException ex)
			{
				throw new RendererException($"The browser {executable} did not start{(user == null ? "" : $" as the user {user}, who needs to reach the program, the folder {settings.DataFolder} and the display")}. {ex.Message}");
			}

			if (lookChanged)
			{
				try
				{
					await browser.Send("PWA.uninstall", new { manifestId });
				}
				catch (RendererException)
				{
					// Not installed yet: the first run of this folder.
				}
			}

			try
			{
				await browser.Send("PWA.install", new { manifestId, installUrlOrBundleUrl = $"http://127.0.0.1:{installation.Port}/" });
			}
			catch (RendererException ex) when (ex.Message.Contains("already installed", StringComparison.OrdinalIgnoreCase))
			{
				// Installed on an earlier run.
			}
			await browser.Send("PWA.launch", new { manifestId });

			// A window that has just opened may not have its page in place yet.
			var attaching = Stopwatch.StartNew();
			while (true)
			{
				try
				{
					await AttachToScreen();
					break;
				}
				catch (RendererException ex) when (ex.Message.Contains("Not attached to an active page") && attaching.Elapsed < TimeSpan.FromSeconds(30))
				{
					await Task.Delay(100);
				}
			}
			await browser.Send("Target.setDiscoverTargets", new { discover = true });

			await browser.Send("Browser.setDownloadBehavior", new { behavior = "allowAndName", downloadPath = downloadFolder, eventsEnabled = true });
			await SetWindow(settings);

			if (settings.IconFile != null)
			{
				// The browser's own icon is one of 32 pixels; the taskbar gets the sizes it asks for.
				var pictures = X11WindowIcon.Sizes.Select(size => (size, ScreenServer.Pixels(fileSystem.File.ReadAllBytes(settings.IconFile), size))).ToList();
				_ = X11WindowIcon.Apply(browser.ProcessId, pictures, iconSetting.Token);
			}
		}

		private async Task AttachToScreen()
		{
			target = await FindScreenTarget();
			session = (await browser!.Send("Target.attachToTarget", new { targetId = target, flatten = true }))["sessionId"]!.ToString();
			await browser.Send("Page.enable", sessionId: session);
			mainFrame = (await browser.Send("Page.getFrameTree", sessionId: session))["frameTree"]!["frame"]!["id"]!.ToString();
			await browser.Send("Runtime.enable", sessionId: session);
			await browser.Send("Runtime.addBinding", new { name = Binding }, session);
			await browser.Send("Page.addScriptToEvaluateOnNewDocument", new { source = HostScript() }, session);
			// Loaded again, so the host script is there before the page's own scripts.
			pageLoaded = new(TaskCreationOptions.RunContinuationsAsynchronously);
			await browser.Send("Page.reload", sessionId: session);
			await pageLoaded.Task.WaitAsync(TimeSpan.FromSeconds(60));
		}

		private async Task<string> FindBrowser(string? browserPath)
		{
			if (!string.IsNullOrEmpty(browserPath))
			{
				if (!File.Exists(browserPath)) throw new RendererException($"There is no browser program at {browserPath}");
				return browserPath;
			}
			if (File.Exists(SystemChromium)) return SystemChromium;

			using var playwright = await Playwright.CreateAsync();
			var own = playwright.Chromium.ExecutablePath;
			if (!File.Exists(own))
			{
				logger.LogWarning("There is no Chromium on this machine, installing it");
				await Task.Run(() => Microsoft.Playwright.Program.Main(["install", "chromium"]));
				if (!File.Exists(own)) throw new RendererException("There is no Chromium on this machine and it could not be installed.");
			}
			return own;
		}

		/// <summary>The folder and the folders of the app above it can be passed through by any user, not listed: rwx--x--x.</summary>
		private void MakeReachable(string folder)
		{
			var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(fileSystem.RootDirectory));
			var current = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
			var pass = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
			while (current.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
			{
				File.SetUnixFileMode(current, File.GetUnixFileMode(current) | pass);
				current = Path.GetDirectoryName(current)!;
			}
		}

		private static async Task Chown(string user, params string[] folders)
		{
			var start = new ProcessStartInfo("chown") { RedirectStandardError = true, UseShellExecute = false };
			foreach (var argument in new[] { "-R", "-h", user + ":", "--" }.Concat(folders)) start.ArgumentList.Add(argument);
			using var process = Process.Start(start)!;
			var error = await process.StandardError.ReadToEndAsync();
			await process.WaitForExitAsync();
			if (process.ExitCode != 0) throw new RendererException($"The browser's folders could not be given to the user {user}: {error}");
		}

		private Installation ReadInstallation(string dataFolder)
		{
			var file = Path.Join(dataFolder, "screen.json");
			if (fileSystem.File.Exists(file))
			{
				var saved = JsonConvert.DeserializeObject<Installation>(fileSystem.File.ReadAllText(file));
				if (saved != null) return saved;
			}

			var installation = new Installation(NewAppId(), FreePort());
			fileSystem.File.WriteAllText(file, JsonConvert.SerializeObject(installation));
			return installation;
		}

		// The id of an Isolated Web App served by a developer: base32 of 32 random bytes and the suffix 00 00 02.
		private static string NewAppId()
		{
			const string alphabet = "abcdefghijklmnopqrstuvwxyz234567";
			byte[] bytes = [.. RandomNumberGenerator.GetBytes(32), 0, 0, 2];
			var id = new System.Text.StringBuilder();
			int bits = 0, value = 0;
			foreach (var b in bytes)
			{
				value = (value << 8) | b;
				bits += 8;
				while (bits >= 5)
				{
					id.Append(alphabet[(value >> (bits - 5)) & 31]);
					bits -= 5;
				}
				value &= (1 << bits) - 1;
			}
			if (bits > 0) id.Append(alphabet[(value << (5 - bits)) & 31]);
			return id.ToString();
		}

		private static int FreePort()
		{
			var listener = new TcpListener(IPAddress.Loopback, 0);
			listener.Start();
			var port = ((IPEndPoint)listener.LocalEndpoint).Port;
			listener.Stop();
			return port;
		}

		private static string HostScript()
		{
			using var stream = typeof(ChromiumRenderer).Assembly.GetManifestResourceStream("PLang.WebView.ScreenHost.js")!;
			using var reader = new StreamReader(stream);
			return reader.ReadToEnd();
		}

		private async Task<string> FindScreenTarget()
		{
			var waited = Stopwatch.StartNew();
			while (waited.Elapsed < TimeSpan.FromSeconds(30))
			{
				var targets = (JArray)(await browser!.Send("Target.getTargets"))["targetInfos"]!;
				var found = targets.FirstOrDefault(t => t["url"]!.ToString().StartsWith(origin, StringComparison.Ordinal));
				if (found != null) return found["targetId"]!.ToString();
				await Task.Delay(50);
			}
			throw new RendererException("The screen's window did not open. This Chromium may be too old to hold views.");
		}

		private async Task SetWindow(ScreenSettings settings)
		{
			if (!settings.FullScreen && settings.Width <= 0 && settings.Height <= 0) return;

			var windowId = (await browser!.Send("Browser.getWindowForTarget", new { targetId = target }))["windowId"]!.Value<int>();
			var bounds = new JObject();
			if (settings.FullScreen)
			{
				bounds["windowState"] = "fullscreen";
			}
			else
			{
				if (settings.Width > 0) bounds["width"] = settings.Width;
				if (settings.Height > 0) bounds["height"] = settings.Height;
			}
			await browser.Send("Browser.setWindowBounds", new { windowId, bounds });
		}

		private void OnBrowserEvent(string method, JObject parameters, string? sessionId)
		{
			if (sessionId == session)
			{
				switch (method)
				{
					case "Runtime.executionContextCreated":
						var context = parameters["context"]!;
						var data = context["auxData"];
						if (data?["isDefault"]?.Value<bool>() == true && data["frameId"]?.ToString() == mainFrame
							&& context["origin"]?.ToString() == origin)
						{
							screenContexts[context["id"]!.Value<int>()] = true;
						}
						break;
					case "Runtime.executionContextsCleared":
						screenContexts.Clear();
						break;
					case "Runtime.executionContextDestroyed":
						screenContexts.TryRemove(parameters["executionContextId"]!.Value<int>(), out _);
						break;
					case "Runtime.bindingCalled":
						// Only the screen's own top document may speak, not a frame inside it.
						if (parameters["name"]?.ToString() == Binding && screenContexts.ContainsKey(parameters["executionContextId"]!.Value<int>()))
						{
							OnHostMessage(parameters["payload"]!.ToString());
						}
						break;
					case "Page.loadEventFired":
						pageLoaded.TrySetResult();
						break;
				}
				return;
			}

			switch (method)
			{
				case "Target.targetDestroyed" when parameters["targetId"]?.ToString() == target:
					OnBrowserGone();
					break;
				case "Browser.downloadWillBegin":
					OnDownloadStarted(parameters);
					break;
				case "Browser.downloadProgress":
					OnDownloadProgress(parameters);
					break;
			}
		}

		private void OnHostMessage(string payload)
		{
			try
			{
				var message = CdpPipe.Parse(payload);
				var serializer = JsonSerializer.CreateDefault();
				RendererEvent? raised = message["type"]?.ToString() switch
				{
					"message" => new ScreenMessage(message["data"]),
					"navigated" => new ViewNavigated(message["view"]!.ToObject<ViewState>(serializer)!),
					"loaded" => new ViewLoaded(message["view"]!.ToObject<ViewState>(serializer)!),
					"closed" => new ViewClosed(message["view"]!.ToObject<ViewState>(serializer)!),
					"window" => new WindowRequested(message["window"]!.ToObject<NewWindow>(serializer)!),
					"ask" => new AskRequested(message["request"]!.ToObject<ViewRequest>(serializer)!),
					"chunk" => new Recorded(message["chunk"]!.ToObject<RecordingChunk>(serializer)!),
					"recordingEnded" => new Recorded(message["chunk"]!.ToObject<RecordingChunk>(serializer)! with { IsLast = true }),
					_ => null
				};
				if (raised is AskRequested { Request.Kind: "download" } download)
				{
					lastDownloadView = download.Request.View;
					if (download.Request.Url != null) downloadViews[download.Request.Url] = download.Request.View;
				}
				if (raised != null) Event?.Invoke(raised);
			}
			catch (JsonException ex)
			{
				logger.LogWarning(ex, "The screen sent a message that could not be read");
			}
		}

		private void OnDownloadStarted(JObject parameters)
		{
			var url = parameters["url"]!.ToString();
			var view = downloadViews.TryRemove(url, out var asked) ? asked : lastDownloadView;
			if (view == null) return;

			// The name comes from the web site: the file name only, never a path.
			var name = Path.GetFileName(parameters["suggestedFilename"]?.ToString() ?? "");
			if (name is "" or "." or "..") name = "download";
			downloads[parameters["guid"]!.ToString()] = new Download(view, name, url, "");
		}

		private void OnDownloadProgress(JObject parameters)
		{
			var state = parameters["state"]?.ToString();
			if (state == "inProgress") return;

			var guid = parameters["guid"]!.ToString();
			if (!downloads.TryRemove(guid, out var download) || state != "completed") return;

			try
			{
				// The browser's user writes in downloadFolder, so the file is moved to a folder it has no access to
				// before it is trusted. A link left in the file's place is moved as a link and removed here.
				var folder = Path.Join(Path.GetDirectoryName(downloadFolder), "downloaded", guid);
				fileSystem.Directory.CreateDirectory(folder);
				var path = Path.Join(folder, download.FileName);
				File.Move(Path.Join(downloadFolder, guid), path);
				if (new FileInfo(path).LinkTarget != null)
				{
					File.Delete(path);
					return;
				}
				Event?.Invoke(new DownloadFinished(download with { Path = path }));
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
			{
				logger.LogWarning(ex, "The download of {FileName} could not be kept", download.FileName);
			}
		}

		private void OnBrowserGone()
		{
			if (Interlocked.Exchange(ref closed, 1) == 1) return;

			// Not on the reading thread, which closing needs.
			_ = Task.Run(async () =>
			{
				await Close();
				Event?.Invoke(new ScreenClosed());
			});
		}

		private async Task<JToken?> Evaluate(string expression)
		{
			if (browser == null) throw new RendererException("The screen is closed");

			var result = await browser.Send("Runtime.evaluate", new { expression, awaitPromise = true, returnByValue = true, userGesture = true }, session);
			var error = result["exceptionDetails"];
			if (error != null)
			{
				var description = error["exception"]?["description"]?.ToString() ?? error["exception"]?["value"]?.ToString() ?? error["text"]!.ToString();
				throw new RendererException(description.Split('\n')[0]);
			}
			return result["result"]?["value"];
		}

		private Task<JToken?> Host(string method, params object?[] arguments)
		{
			var list = string.Join(",", arguments.Select(a => JsonConvert.SerializeObject(a)));
			return Evaluate($"window.__plangViews.{method}({list})");
		}

		public Task OpenView(string view, string element, string? url, string? profile, string? fromWindow)
			=> Host("open", new { view, element, url, profile, fromWindow });
		public Task Navigate(string view, string url) => Host("navigate", view, url);
		public Task Back(string view) => Host("back", view);
		public Task Forward(string view) => Host("forward", view);
		public Task Reload(string view) => Host("reload", view);
		public Task Stop(string view) => Host("stop", view);
		public Task Focus(string view) => Host("focus", view);

		public async Task Type(string view, string text)
		{
			await Focus(view);
			await browser!.Send("Input.insertText", new { text }, session);
		}

		public async Task StartRecording(string kind, int chunkMilliseconds)
		{
			if (browser == null) throw new RendererException("The screen is closed");

			// The app asked for the recording, so the screen's own page is let use the devices; web content in a view is
			// not, it asks through `on request`.
			var permissions = kind switch { "camera" => new[] { "videoCapture" }, "microphone" => new[] { "audioCapture" }, _ => new[] { "audioCapture", "videoCapture" } };
			await browser.Send("Browser.grantPermissions", new { origin, permissions });
			await Host("startRecording", kind, chunkMilliseconds);
		}
		public Task StopRecording() => Host("stopRecording");

		public async Task<byte[]> Screenshot(string? view, string? element)
		{
			if (browser == null) throw new RendererException("The screen is closed");

			var area = view == null && element == null ? null : (JObject)(await Host("area", view, element))!;
			var shot = await browser.Send("Page.captureScreenshot", new { format = "png" }, session);
			var png = Convert.FromBase64String(shot["data"]!.ToString());
			return area == null ? png : Crop(png, area);
		}

		// The part is cut from the picture of the whole screen: with the browser's own clip the pages in the views are drawn
		// shifted by where the window is on the display.
		private static byte[] Crop(byte[] png, JObject area)
		{
			using var whole = SKBitmap.Decode(png);
			var scale = whole.Width / area["viewport"]!.Value<float>();
			var part = SKRectI.Round(SKRect.Create(area["x"]!.Value<float>() * scale, area["y"]!.Value<float>() * scale,
				area["width"]!.Value<float>() * scale, area["height"]!.Value<float>() * scale));
			if (!part.IntersectsWith(new SKRectI(0, 0, whole.Width, whole.Height))) throw new RendererException("It is outside what the screen shows");
			part.Intersect(new SKRectI(0, 0, whole.Width, whole.Height));

			using var cut = new SKBitmap();
			whole.ExtractSubset(cut, part);
			using var data = cut.Encode(SKEncodedImageFormat.Png, 100);
			return data.ToArray();
		}

		public Task<JToken?> Run(string? view, string script)
			=> view == null ? Evaluate(script) : Host("run", view, script);

		public async Task Answer(string requestId, bool allow, string? text)
		{
			var answered = await Host("answer", requestId, allow, text);
			if (answered?.Value<bool>() != true) throw new RendererException("That request is no longer waiting for an answer");
		}

		public async Task<List<ViewState>> ListViews() => (await Host("list"))!.ToObject<List<ViewState>>()!;
		public Task ClearData(string view) => Host("clear", view);
		public Task CloseView(string view) => Host("close", view);

		public async Task Close()
		{
			Interlocked.Exchange(ref closed, 1);
			iconSetting.Cancel();
			var current = Interlocked.Exchange(ref browser, null);
			if (current != null)
			{
				try
				{
					// Closed by the browser itself, so cookies and storage are written to disk.
					await current.Send("Browser.close").WaitAsync(TimeSpan.FromSeconds(5));
				}
				catch (Exception ex) when (ex is RendererException or TimeoutException)
				{
					logger.LogDebug(ex, "The browser did not answer the request to close, its process is ended");
				}
				current.Dispose();
			}
			server?.Dispose();
		}

		public async ValueTask DisposeAsync()
		{
			await Close();
		}
	}
}
