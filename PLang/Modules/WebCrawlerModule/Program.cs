using AngleSharp.Dom;
using HtmlAgilityPack;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;
using NBitcoin;
using NBitcoin.Secp256k1;
using Newtonsoft.Json.Linq;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Exceptions;
using PLang.Interfaces;
using PLang.Models;
using PLang.Modules.WebCrawlerModule.Models;
using PLang.Runtime;
using PLang.Utils;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace PLang.Modules.WebCrawlerModule
{

	public record BrowserStart(string BrowserType, bool Headless, string ProfileName, bool KioskMode,
		Dictionary<string, object>? ArgumentOptions, int? TimeoutInSeconds, bool HideTestingMode, int CloseAfterIdleMinutes, string? BrowserPath);

	public class BrowserModuleData
	{
		public BrowserInstance? BrowserInstance { get; set; }
		// How the browser was last started, so one the idle timer closed comes back the same way
		// on the next call, headless and with its profile, instead of with the method defaults.
		public BrowserStart? LastStart { get; set; }
		public string Url { get; set; }
		public string CssSelector { get; set; }
		public Microsoft.Playwright.IResponse? Response { get; internal set; }
		public Microsoft.Playwright.IRequest Request { get; internal set; }
		public IConsoleMessage Console { get; internal set; }
		public List<IDialog>? Dialogs { get; internal set; }
		public IFileChooser FileChooser { get; internal set; }
		public IDownload Download { get; internal set; }
	}

	[Description("Run a browser instance, browse a website, input values and click on html elements, sendkeys, wait for browser and extract content. Never for `redirect to ...`: a redirect sends the visitor of a web request elsewhere, which is the webserver's job")]
	[PLang.Attributes.Effect(PLang.Attributes.Effects.External)]
	public sealed class Program : BaseProgram, IAsyncConstructor, IDisposable
	{

		private readonly IPLangFileSystem fileSystem;
		private readonly ILogger logger;
		private readonly IEngine engine;
		private readonly IPseudoRuntime runtime;
		private readonly ProgramFactory programFactory;
		private BrowserModuleData data;

		private object locker = new object();
		private bool disposed;

		public Program(IPLangFileSystem fileSystem, ILogger logger, IEngine engine, IPseudoRuntime runtime, ProgramFactory programFactory) : base()
		{
			this.fileSystem = fileSystem;
			this.logger = logger;
			this.engine = engine;
			this.runtime = runtime;
			this.programFactory = programFactory;			
		}

		private const string BrowserDataKeyPrefix = "BrowserModuleData_";
		private const string CurrentProfileKey = "BrowserModuleProfile";
		private const string DefaultProfile = "default";

		// One browser per profile, and every goal and every web request gets the one that belongs
		// to the profile they ask for. A step that names no profile uses the default one.
		//
		// The data used to live in PLangContext, which is new for each web request, so a goal could
		// open a browser and sign in and the route next door would find nothing, try to start its
		// own, and fail with "Cannot start a headed browser" because the defaults say headless
		// false. The appContext injected into a module is no better: an engine rented from the pool
		// brings its own container with its own one. engine.GetAppContext() is the app wide one, a
		// rented engine adopts its parent's in Engine.Reset, and it is where the file watchers
		// already live.
		private static string ProfileKey(string? profileName)
		{
			if (string.IsNullOrWhiteSpace(profileName)) return DefaultProfile;
			return profileName.Trim();
		}

		// The root engine's app context is the one every request shares. A pooled engine gets its
		// own from its own container in Engine.Init and only adopts its parent's when it is reset,
		// so asking this engine is not enough: a web request would get a context of its own and
		// with it a second browser.
		private PLangAppContext GetAppWideContext()
		{
			IEngine rootEngine = engine;
			while (rootEngine.ParentEngine != null)
			{
				rootEngine = rootEngine.ParentEngine;
			}
			return rootEngine.GetAppContext();
		}

		private BrowserModuleData GetData(string? profileName = null)
		{
			var appWideContext = GetAppWideContext();
			string profile = string.IsNullOrWhiteSpace(profileName)
				? appWideContext.GetOrDefault<string>(CurrentProfileKey) ?? DefaultProfile
				: ProfileKey(profileName);

			var browserData = appWideContext.GetOrDefault<BrowserModuleData>(BrowserDataKeyPrefix + profile);
			if (browserData == null)
			{
				browserData = new BrowserModuleData();
				appWideContext.AddOrReplace(BrowserDataKeyPrefix + profile, browserData);
			}

			appWideContext.AddOrReplace(CurrentProfileKey, profile);
			data = browserData;
			return browserData;
		}

		public async Task<IError?> AsyncConstructor()
		{
			GetData();
			return null;
		}

		public async Task<BrowserInstance> GetBrowserInstance(string browserType = "Chrome", bool headless = false, string profileName = "",
			bool kioskMode = false, Dictionary<string, object>? argumentOptions = null, int? timoutInSeconds = 30, bool hideTestingMode = false,
			GoalToCallInfo? onRequest = null, GoalToCallInfo? onResponse = null, int closeAfterIdleMinutes = 10, string? browserPath = null)
		{
			// A step that names a profile works on that profile's browser, a step that names none
			// works on the one in use, the default profile until something says otherwise.
			GetData(profileName);

			// An instance the idle timer has closed is gone, the next use starts a fresh one the way
			// the last one was started. A caller that says nothing, ExtractContent say, gets the old
			// settings; a caller that asks for something, headless or a profile, is honoured.
			if (data.BrowserInstance != null && data.BrowserInstance.IsDisposed)
			{
				data.BrowserInstance = null;
				var last = data.LastStart;
				if (last != null)
				{
					browserType = browserType == "Chrome" ? last.BrowserType : browserType;
					headless = headless || last.Headless;
					profileName = string.IsNullOrEmpty(profileName) ? last.ProfileName : profileName;
					kioskMode = kioskMode || last.KioskMode;
					argumentOptions ??= last.ArgumentOptions;
					timoutInSeconds ??= last.TimeoutInSeconds;
					hideTestingMode = hideTestingMode || last.HideTestingMode;
					closeAfterIdleMinutes = closeAfterIdleMinutes == 10 ? last.CloseAfterIdleMinutes : closeAfterIdleMinutes;
					browserPath = string.IsNullOrEmpty(browserPath) ? last.BrowserPath : browserPath;
				}
			}

			var instance = data.BrowserInstance ?? await StartBrowser(browserType, headless, profileName, kioskMode, argumentOptions, timoutInSeconds,
				hideTestingMode, onRequest, onResponse, closeAfterIdleMinutes, browserPath);
			instance.Touch();
			return instance;
		}

		// The runtime disposes a module instance when the goal that used it ends. The browser is not
		// that instance's to close: starting one costs seconds, and a sub goal that takes a
		// screenshot would otherwise shut the browser its caller is still using. The browser
		// lives in the context until close browser is called or it has sat idle, see BrowserInstance.
		public void Dispose()
		{
			this.disposed = true;
		}

		private string GetChromeUserDataDir()
		{
			string userDataDir = "";
			string userName = Environment.UserName;

			if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			{
				userDataDir = $@"C:\Users\{userName}\AppData\Local\Google\Chrome\User Data";
			}
			else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
			{
				userDataDir = $@"/Users/{userName}/Library/Application Support/Google/Chrome";
			}
			else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
			{
				userDataDir = $@"/home/{userName}/.config/google-chrome";
			}

			return userDataDir;
		}

		[Description("browserType=Chrome|Edge|Firefox|Safari. hideTestingMode tries to disguise that it is a bot: the page does not see that a program drives the browser (navigator.webdriver is false). when user want to use the default profile, set profileName=\"default\". profileName written as a folder path, e.g. \"/.db/browser\", is the folder the browser profile lives in: it is created if missing and everything the page stores, cookies, localStorage and IndexedDB, is still there on the next call and after a restart. Without it the browser starts empty each time, so anything the site remembers about the visitor, a signed in session included, is gone. " + BrowserPathDescription)]
		public async Task<BrowserInstance> StartBrowser(string browserType = "Chrome", bool headless = false, string profileName = "",
			bool kioskMode = false, Dictionary<string, object>? argumentOptions = null, int? timoutInSeconds = 30, bool hideTestingMode = false,
			GoalToCallInfo? onRequest = null, GoalToCallInfo? onResponse = null, int closeAfterIdleMinutes = 10, string? browserPath = null,
			GoalToCallInfo? onClose = null, GoalToCallInfo? onDownload = null)
		{
			// The profile the step names decides which browser this is. Starting one makes it the
			// one in use, so the steps that follow and name no profile work on it.
			GetData(profileName);

			var browserInstance = data.BrowserInstance;
			if (browserInstance != null && !browserInstance.IsDisposed)
			{
				SetBrowserGoals(browserInstance, onDownload, onClose);
				return browserInstance;
			}

			if (!headless
				&& !RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
				&& !RuntimeInformation.IsOSPlatform(OSPlatform.OSX)
				&& string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY"))
				&& string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")))
			{
				throw new ExceptionWrapper(new ProgramError("Cannot start a headed browser: there is no display (DISPLAY is not set), so a visible browser window would crash. Call this method with headless set to true.", goalStep, Key: "NoDisplayForHeadedBrowser"));
			}

			if (!ChromiumSandbox && !headless) logger.LogWarning("plang runs as root, so the browser runs without its sandbox. Run the app as another user to have it.");

			var playwright = await Playwright.CreateAsync();
			// GetPath keeps a drive root path as "//usr/bin/x" on Linux (plang's file system form); the OS gets "/usr/bin/x".
			var executablePath = string.IsNullOrEmpty(browserPath) ? null : Path.GetFullPath(GetPath(browserPath));
			IBrowserContext browser;
			// The step's timeout, but at least 30 seconds: a slow machine takes a while to start a browser.
			var startTimeout = TimeSpan.FromSeconds(Math.Max(timoutInSeconds ?? 30, 30));
			try
			{
				browser = await GetBrowserType(playwright, browserType, headless, profileName, kioskMode, argumentOptions, hideTestingMode, executablePath, startTimeout);
			}
			catch (System.TimeoutException ex)
			{
				// Disposing playwright also ends the browser it started.
				playwright.Dispose();
				throw new ExceptionWrapper(new ProgramError($"The browser did not start within {startTimeout.TotalSeconds} seconds. A machine policy that blocks developer tools (DeveloperToolsAvailability) does this, as does a profile folder another browser has open. " + ex.Message, goalStep, Key: "BrowserStartTimeout"));
			}
			catch (PlaywrightException ex) when (ChromiumSandbox && ex.Message.Contains("sandbox", StringComparison.OrdinalIgnoreCase))
			{
				playwright.Dispose();
				throw new ExceptionWrapper(new ProgramError("The browser could not start with its sandbox. Let this machine run it (see KioskBrowser.md), or start the browser without it by adding `arguments --no-sandbox` to the step. " + ex.Message, goalStep, Key: "BrowserSandbox"));
			}

			browser.SetDefaultTimeout((timoutInSeconds ?? 30) * 1000);

			browserInstance = new BrowserInstance(playwright, browser,
				closeAfterIdleMinutes == 0 ? Timeout.InfiniteTimeSpan : TimeSpan.FromMinutes(Math.Max(1, closeAfterIdleMinutes)), logger);
			data.BrowserInstance = browserInstance;
			data.LastStart = new BrowserStart(browserType, headless, profileName, kioskMode, argumentOptions, timoutInSeconds, hideTestingMode, closeAfterIdleMinutes, browserPath);

			await browser.RouteAsync("*/**", async route =>
			{
				var routeAsyncUrl = browserInstance.RouteAsyncByUrl;
				if (routeAsyncUrl == null)
				{
					await route.ContinueAsync();
				}
				else
				{
					var request = route.Request;
					RouteAsync? routeAsync = null;
					foreach (var routeUrl in routeAsyncUrl)
					{
						try
						{
							if (routeUrl.Key == "**/*")
							{
								routeAsync = routeUrl.Value;
								break;
							}
							else if (Regex.IsMatch(request.Url, routeUrl.Key, RegexOptions.IgnoreCase))
							{
								routeAsync = routeUrl.Value;
								break;
							}
						}
						catch (Exception ex)
						{
							logger.LogError(ex, $"Error parsing regex for {request.Url}");
						}
					}


					if (routeAsync == null)
					{
						await route.ContinueAsync();
					}
					else
					{
						var filteredHeaders = route.Request.Headers;

						filteredHeaders = filteredHeaders
							.Where(kv => !routeAsync.HeadersToRemove
								.Any(h => kv.Key.Equals(h, StringComparison.OrdinalIgnoreCase)))
							.ToDictionary(kv => kv.Key, kv => kv.Value);

						var options = new RouteContinueOptions();
						options.Headers = filteredHeaders;

						//await route.FetchAsync(options);
						await route.ContinueAsync(options);
					}
				}


			});

			var callGoal = programFactory.GetProgram<CallGoalModule.Program>(goalStep);
			if (onRequest != null)
			{
				browser.Request += async (sender, e) =>
				{
					await RunEventGoal(callGoal, onRequest, new() { ["!sender"] = sender, ["!request"] = WebCrawlerHelper.GetRequest(e), ["!PlaywrightRequest"] = e });
				};
			}

			if (onResponse != null)
			{
				browser.Response += async (sender, e) =>
				{
					var response = await WebCrawlerHelper.GetResponse(e);
					if (response == null) return;

					await RunEventGoal(callGoal, onResponse, new() { ["!sender"] = sender, ["!response"] = response });
				};
			}
			SetBrowserGoals(browserInstance, onDownload, onClose);
			return browserInstance;
		}


		private async Task<IBrowserContext> GetBrowserType(IPlaywright playwright, string browserType, bool headless,
			string profileName, bool kioskMode, Dictionary<string, object>? argumentOptions, bool hideTestingMode, string? executablePath, TimeSpan startTimeout)
		{
			switch (browserType)
			{
				case "Edge":
					throw new NotImplementedException("Not implemented for Safari. You can help building plang https://github.com/PLangHQ");
				case "Firefox":
					throw new NotImplementedException("Not implemented for Firefox. You can help building plang https://github.com/PLangHQ");
				case "Safari":
					throw new NotImplementedException("Not implemented for Safari. You can help building plang https://github.com/PLangHQ");
				default:
					return await GetChromeDriver(playwright, headless, profileName, kioskMode, argumentOptions, hideTestingMode, executablePath, startTimeout);
			}
		}

		private const string BrowserPathDescription = "browserPath is the browser program to run instead of the Chromium plang downloads, e.g. the one the operating system installs: 'use browser //usr/bin/chromium' => browserPath: \"//usr/bin/chromium\". Leave it empty when the step names no browser program. "
			+ "argumentOptions are the browser's command line switches, one entry per switch, the switch name as key and its value as value, empty for a switch without a value: 'arguments --disable-gpu, --lang=is' => argumentOptions: {\"--disable-gpu\": \"\", \"--lang\": \"is\"}. "
			+ "The browser runs in its sandbox unless the app runs as root; 'without sandbox' => argumentOptions: {\"--no-sandbox\": \"\"}";

		// Playwright starts Chromium with --no-sandbox unless told otherwise. Chromium cannot run its sandbox as root on
		// Linux and macOS. A step turns it off with the switch --no-sandbox in its arguments.
		private static readonly bool ChromiumSandbox = OperatingSystem.IsWindows() || !Environment.IsPrivilegedProcess;

		[Description("Get elements from page by cssSelector, when cssSelector is null it uses that last element accessed. parentElement is either cssSelector or an PlangWebElement being references")]
		public async Task<(List<PlangWebElement>?, IError?)> GetElements(string? cssSelector = null, object? parentElement = null)
		{
			var plangParentElement = parentElement as PlangWebElement;
			if (parentElement != null && plangParentElement == null)
			{
				(plangParentElement, var error) = await GetElement(parentElement.ToString());
				if (error != null) return (null, error);
			}

			
			var result = await GetWebElements(cssSelector, plangParentElement);
			if (result.Error != null) return (null, result.Error);
			if (result.Elements == null || result.Elements.Count == 0) return (new(), null);

			List<PlangWebElement> elements = new();
			foreach (var element in result.Elements)
			{
				var plangElement = await GetPlangWebElement(element);
				if (plangElement != null) elements.Add(plangElement);
			}
			return (elements, null);
		}

		[Description("Gets one element from the dom by cssSelector, when cssSelector is null it uses that last element accessed. parentElement is either cssSelector or an PlangWebElement being references. position=null|first|last|idx|%variable%, idx is a number")]
		public async Task<(PlangWebElement?, IError?)> GetElement(string? cssSelector = null, object? parentElement = null, string? position = null)
		{
			var result = await GetWebElements(cssSelector);
			if (result.Error != null) return (null, result.Error);

			IElementHandle element = result.Elements.FirstOrDefault();
			if (position != null)
			{
				if (position.Equals("last", StringComparison.OrdinalIgnoreCase))
				{
					element = result.Elements.LastOrDefault();
				}
				else if (int.TryParse(position, out int idx))
				{
					element = result.Elements.ElementAt(idx);
				}
			}
			


			return (await GetPlangWebElement(element), null);
		}

		private async Task<(IReadOnlyList<IElementHandle>? Elements, IError? Error)> GetWebElements(string cssSelector, PlangWebElement? parentElement = null)
		{
			if (cssSelector == null) cssSelector = await GetCssSelector();

			var page = await GetPage();

			var elements = await page.QuerySelectorAllAsync(cssSelector);
			if (elements == null) return (null, new ProgramError($"Element {cssSelector} does not exist.", goalStep, function));

			SetCssSelector(cssSelector);

			return (elements, null);


		}

		public async Task CloseBrowser()
		{
			var browser = data.BrowserInstance;
			if (browser == null || data.BrowserInstance == null) return;

			await data.BrowserInstance.Dispose();

			data.BrowserInstance = null;
			
			
		}


		public async Task WaitForUrl(string expectedUrl, int timeoutInSeconds)
		{
			var page = await GetPage();

			await page.WaitForURLAsync(expectedUrl, new PageWaitForURLOptions() { Timeout = timeoutInSeconds * 1000 });
		}

		public async Task<IPage> GetPage(int idx = -1)
		{
			var browserInstance = await GetBrowserInstance();
			return await browserInstance.GetCurrentPage(idx);
		}


		[Description("opens a page to a url in a browser this app runs. Never for `redirect to ...` (the webserver redirects the visitor). browserType=Chrome|Edge|Firefox|IE|Safari. hideTestingMode tries to disguise that it is a bot: the page does not see that a program drives the browser (navigator.webdriver is false). waitAfterInMilliseconds pauses after the page has loaded, for a page whose client script paints the content a moment later, e.g. 'navigate to x, wait 3 seconds' => waitAfterInMilliseconds: 3000. The browser stays open across goals until 'close browser' or until it has been unused for closeAfterIdleMinutes. closeAfterIdleMinutes=0 means never close it for being idle, e.g. 'never close the browser' or 'keep the browser open' => closeAfterIdleMinutes: 0. " + BrowserPathDescription)]
		public async Task NavigateToUrl(string url, string browserType = "Chrome", bool headless = false,
				string profileName = "", bool kioskMode = false, Dictionary<string, object>? argumentOptions = null,
				int? timeoutInSeconds = null, bool hideTestingMode = false, int pageIndex = -1, int waitAfterInMilliseconds = 0, int closeAfterIdleMinutes = 10,
				GoalToCallInfo? onRequest = null, GoalToCallInfo? onResponse = null, GoalToCallInfo? onWebsocketReceived = null, GoalToCallInfo? onWebsocketSent = null,
				GoalToCallInfo? onConsoleOutput = null, GoalToCallInfo? onWorker = null,
				GoalToCallInfo? onDialog = null, GoalToCallInfo? onLoad = null, GoalToCallInfo? onDOMLoad = null, GoalToCallInfo? onFileChooser = null,
				GoalToCallInfo? onIFrameLoad = null, GoalToCallInfo? onDownload = null, string? browserPath = null, GoalToCallInfo? onClose = null)
		{
			if (string.IsNullOrEmpty(url))
			{
				throw new RuntimeException("url cannot be empty");
			}
			this.engine.Name = url;

			// A url without a scheme ("example.com/x") is a web address; one with a scheme (http, file, data, about) is used as written.
			if (!url.Contains("://") && !url.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("about:", StringComparison.OrdinalIgnoreCase))
			{
				url = "https://" + url;
			}

			var pageGotoOptions = new PageGotoOptions();
			pageGotoOptions.WaitUntil = WaitUntilState.DOMContentLoaded;
			if (timeoutInSeconds != null)
			{
				pageGotoOptions.Timeout = timeoutInSeconds.Value * 1000;
			}

			var browser = await GetBrowserInstance(browserType, headless, profileName, kioskMode, argumentOptions, timeoutInSeconds, hideTestingMode, onRequest, onResponse, closeAfterIdleMinutes, browserPath);
			IPage page = await GetPage(pageIndex);
			if (onClose != null) KeepUntilClosed(browser, onClose);
			BindEventsToPage(page, url, onRequest, onResponse, onWebsocketReceived, onWebsocketSent,
					onConsoleOutput, onWorker,
					onDialog, onLoad, onDOMLoad, onFileChooser,
					onIFrameLoad, onDownload);


			var response = await page.GotoAsync(url, pageGotoOptions);
			data.Response = response;

			var wrappedResponse = await WebCrawlerHelper.GetResponse(response);
			memoryStack.Put(goal.GoalName + ".response", wrappedResponse, goalStep: goalStep);

			if (waitAfterInMilliseconds > 0) await Task.Delay(waitAfterInMilliseconds);
		}

		public async Task<object> ExtractClassesToList(string[] cssSelectors, string fromCssSelector)
		{
			var page = await GetPage();
			var elements = await page.QuerySelectorAllAsync(fromCssSelector);
			List<string> classes = new List<string>();
			foreach (var element in elements)
			{
				foreach (var cssSelector in cssSelectors)
				{
					var classList = await element.EvaluateAsync<string[]>($@"
const rows = document.querySelectorAll(%fromCssSelector%);
const cssSelectors = %cssSelectors%;
const result = Array.from(rows).map(tr => {{
    const obj = {{}};
    cssSelectors.forEach(({{ key, selector }}) => {{
        obj[key] = tr.querySelector(selector)?.textContent?.trim() || '';
        obj['html'] = tr.querySelector(selector)?.innerHTML?.trim() || '';
        obj['outerHtml'] = tr.querySelector(selector)?.innerHTML?.trim() || '';
    }});
    return obj;
}}).filter(obj => Object.values(obj).some(val => val)); 
return result;");
					if (classList != null)
					{
						classes.AddRange(classList);
					}
				}
			}
			return classes;
		}

		public async Task ScrollToBottom()
		{
			var page = await GetPage();
			await page.EvaluateAsync("window.scrollTo(0, document.body.scrollHeight);");
		}
		public async Task ScrollToElementByCssSelector(string cssSelector)
		{
			var page = await GetPage();
			var element = page.QuerySelectorAsync(cssSelector);
			await page.EvaluateAsync("(element) => { element.scrollIntoView(true);", element);
		}

		public async Task ScrollToElement(PlangWebElement element)
		{
			var page = await GetPage();
			await page.EvaluateAsync("(element) => { element.scrollIntoView(true);", element.WebElement);
		}

		[Description("operatorOnText can be equals|contains|startswith|endswith")]
		public async Task<PlangWebElement?> GetElementByText(string text, string operatorOnText = "equals", int? timeoutInSeconds = null, string? cssSelector = null)
		{
			var page = await GetPage();

			string escapedText = Regex.Escape(text);
			string pattern = operatorOnText switch
			{
				"equals" => $"^{escapedText}$",
				"startswith" => $"^{escapedText}",
				"endswith" => $"{escapedText}$",
				_ => escapedText
			};

			var locator = page.Locator($"text=/{pattern}/i");
			await locator.First.WaitForAsync();
			var element = await locator.First.ElementHandleAsync();

			if (element != null) return await GetPlangWebElement(element);
			return null;
		}

		public record AssertCheck(string TextToFind, string ErrorMessage, string Comparer = "contains", string? CssSelector = null);
		public async Task<IError?> AssertPageContains(AssertCheck assertCheck)
		{
			var page = await GetPage();
			var cssSelector = assertCheck.CssSelector ?? "html";
			var pageContent = await page.InnerHTMLAsync(cssSelector);
			if (pageContent.Contains(assertCheck.TextToFind, StringComparison.OrdinalIgnoreCase)) return null;

			return new AssertError(assertCheck.ErrorMessage, assertCheck.TextToFind, "", goalStep);
		}

		public async Task<IError?> ReloadPage(PageReloadOptions? options = null)
		{
			var page = await GetPage();
			var response = await page.ReloadAsync();
			return null;
		}
		public async Task WaitForElementToAppear(string cssSelector, int timeoutInSeconds = 30, bool waitForElementToChange = false)
		{
			var timeoutMs = timeoutInSeconds * 1000;
			var page = await GetPage();

			var locator = page.Locator(cssSelector);
			await locator.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = timeoutMs });

			if (waitForElementToChange)
			{
				// Get the original element content
				var originalContent = await locator.InnerHTMLAsync();

				// Wait for the element content to change
				await page.WaitForFunctionAsync(
					$"selector => document.querySelector(selector)?.innerHTML !== {EscapeJsString(originalContent)}",
					cssSelector,
					new PageWaitForFunctionOptions { Timeout = timeoutMs }
				);
			}
		}

		private static string EscapeJsString(string value)
		{
			return value.Replace("'", "\\'").Replace("\"", "\\\"");
		}

		public async Task SetFocus(string? cssSelector = null, int? timoutInSeconds = null)
		{
			var page = await GetPage();
			cssSelector = await GetCssSelector(cssSelector);

			await page.FocusAsync(cssSelector, new PageFocusOptions() { Timeout = timoutInSeconds * 1000 });
		}

		public async Task ClickOnElement(PlangWebElement element)
		{
			await element.WebElement.ClickAsync();
		}

		[Description("waitAfterInMilliseconds pauses after the click, for a page that repaints a moment later, e.g. 'click #next, wait 2 seconds' => waitAfterInMilliseconds: 2000")]
		public async Task Click(string cssSelector, int elementAtToClick = 0, bool clickAllMatchingElements = false, int? timeoutInSeconds = null, int waitAfterInMilliseconds = 0)
		{
			var page = await GetPage();
			var elements = await page.QuerySelectorAllAsync(cssSelector);
			if (elements.Count == 0)
			{
				throw new RuntimeException($"No element matches {cssSelector} on the page");
			}
			if (clickAllMatchingElements)
			{
				foreach (var element in elements)
				{
					await element.ClickAsync(new ElementHandleClickOptions() { Timeout = timeoutInSeconds * 1000 });
				}
			}
			else
			{
				var element = elements[elementAtToClick];
				await element.ClickAsync(new ElementHandleClickOptions() { Timeout = timeoutInSeconds * 1000 });
			}

			if (waitAfterInMilliseconds > 0) await Task.Delay(waitAfterInMilliseconds);
		}
		/*
		 * 
		 **/
		public async Task<string?> AcceptAlert()
		{
			var page = await GetPage();
			List<IDialog>? dialogs = data.Dialogs;
			if (dialogs.Count == 0) return null;

			string message = "";
			foreach (var dialog in dialogs)
			{
				message = dialog.Message;
				await dialog.AcceptAsync();
				dialogs.Remove(dialog);
			}

			data.Dialogs = null;

			return message;
		}



		[Description("url can be regex. when user does not define url match all with url=**/*")]
		public async Task RemoveHeaderFromRequest(string url, List<string> headersToRemove)
		{
			var browserInstance = await GetBrowserInstance();
			var routeAsyncUrls = browserInstance.RouteAsyncByUrl;
			if (!routeAsyncUrls.TryGetValue(url, out RouteAsync? route))
			{
				route = new RouteAsync(headersToRemove);
				routeAsyncUrls.Add(url, route);
			}
			else
			{
				route.HeadersToRemove.AddRange(headersToRemove);
				routeAsyncUrls[url] = route;
			}

			browserInstance.RouteAsyncByUrl = routeAsyncUrls;
		}


		private async Task<string> GetCssSelector(string? cssSelector = null)
		{
			if (!string.IsNullOrEmpty(cssSelector)) return cssSelector;

			if (string.IsNullOrEmpty(cssSelector) && context.ContainsKey("prevCssSelector"))
			{
				cssSelector = context["prevCssSelector"]?.ToString();
			}

			if (string.IsNullOrEmpty(cssSelector))
			{
				cssSelector = "html";
			}

			return cssSelector;
		}
		private void SetCssSelector(string? cssSelector)
		{
			appContext.AddOrReplace("prevCssSelector", cssSelector);
		}

		[Description("Writes a text to an element")]
		public async Task SendKey(string value, string? cssSelector = null, int? timeoutInSeconds = null, bool humanStyle = false)
		{
			var page = await GetPage();
			// The selector the step names was thrown away here and GetCssSelector fell back to the
			// previous one, or to html, so `input "x" into #email` typed into the document instead
			// of the field and playwright answered "Element is not an <input>".
			cssSelector = await GetCssSelector(cssSelector);

			var element = await page.QuerySelectorAsync(cssSelector);
			if (element == null) return;

			if (humanStyle)
			{
				await element.TypeAsync(value, new ElementHandleTypeOptions() { Timeout = timeoutInSeconds * 1000 });
			}
			else
			{
				await element.FillAsync(value, new ElementHandleFillOptions() { Timeout = timeoutInSeconds * 1000 });
			}
		}

		[Description("set the text of an element other than input by cssSelector")]
		public async Task SetTextOnElement(string text, string? cssSelector = null, int? timeoutInSeconds = null, bool clearElementFirst = false)
		{
			await SendKey(text, cssSelector, timeoutInSeconds);
		}

		[Description("set the value of an input by cssSelector")]
		public async Task Input(string value, string? cssSelector = null, int? timeoutInSeconds = null)
		{
			await SendKey(value, cssSelector, timeoutInSeconds);
		}

		[Description("Puts one or more files into a file input (input[type=file]) by cssSelector, e.g. `upload file \"/files/invoice.pdf\" to \"#attachment\"` => paths [\"/files/invoice.pdf\"], cssSelector \"#attachment\". Several files only when the input allows multiple")]
		public async Task<IError?> UploadFile(List<string> paths, string cssSelector, int? timeoutInSeconds = null)
		{
			if (paths == null || paths.Count == 0)
			{
				return new ProgramError("No file to upload", goalStep, function);
			}

			// Read through the app's file system, so a file the app may not read is not sent to a website either.
			var files = new List<FilePayload>();
			foreach (var path in paths)
			{
				var absolutePath = GetPath(path);
				if (!fileSystem.File.Exists(absolutePath))
				{
					return new ProgramError($"{path} cannot be found ({absolutePath})", goalStep, function, Key: "FileNotFound", StatusCode: 404);
				}
				files.Add(new FilePayload
				{
					Name = Path.GetFileName(absolutePath),
					MimeType = MimeTypeHelper.GetMimeType(absolutePath),
					Buffer = await fileSystem.File.ReadAllBytesAsync(absolutePath)
				});
			}

			var page = await GetPage();
			var options = new LocatorSetInputFilesOptions();
			if (timeoutInSeconds != null) options.Timeout = timeoutInSeconds.Value * 1000;
			await page.Locator(cssSelector).SetInputFilesAsync(files, options);
			SetCssSelector(cssSelector);
			return null;
		}

		[Description("select an option by its value in select input by cssSelector")]
		public async Task SelectByValue(string value, string? cssSelector = null, int? timeoutInSeconds = null)
		{
			var page = await GetPage();
			cssSelector = await GetCssSelector(cssSelector);

			var element = await page.QuerySelectorAsync(cssSelector);
			if (element == null) return;

			await element.SelectOptionAsync(new SelectOptionValue() { Value = value });
			SetCssSelector(cssSelector);
		}

		[Description("select an option by its text in select input by cssSelector")]
		public async Task SelectByText(string text, string? cssSelector = null, int? timeoutInSeconds = null)
		{
			var page = await GetPage();
			cssSelector = await GetCssSelector(cssSelector);

			var element = await page.QuerySelectorAsync(cssSelector);
			if (element == null) return;

			await element.SelectOptionAsync(new SelectOptionValue() { Label = text });
			SetCssSelector(cssSelector);
		}

		public async Task Submit(string? cssSelector = null, int? timeoutInSeconds = null)
		{
			var page = await GetPage();
			cssSelector = await GetCssSelector(cssSelector);

			var element = await page.QuerySelectorAsync(cssSelector);
			if (element == null) return;

			await element.ClickAsync();

			SetCssSelector(cssSelector);
		}
		private async Task<List<PlangWebElement>> GetPlangWebElements(IReadOnlyList<IElementHandle> elements)
		{
			List<PlangWebElement> plangElements = new();
			foreach (var element in elements)
			{
				var e = await GetPlangWebElement(element);
				plangElements.Add(e);
			}
			return plangElements;
		}

		private async Task<PlangWebElement?> GetPlangWebElement(IElementHandle? element)
		{
			if (element == null) return null;
			var plangWebElement = new PlangWebElement();
			plangWebElement.Text = await element.TextContentAsync();

			plangWebElement.TagName = (await element.EvaluateAsync<string>("el => el.tagName")).ToLower();
			plangWebElement.WebElement = element;
			plangWebElement.InnerHtml = await element.InnerHTMLAsync();
			plangWebElement.InnerText = await element.InnerTextAsync();

			return plangWebElement;
		}



		public async Task<List<PlangWebElement>> GetElements(string? cssSelector = null, string? shadowDomCssSelector = null)
		{
			var page = await GetPage();
			cssSelector = await GetCssSelector(cssSelector);

			var elements = await page.QuerySelectorAllAsync(cssSelector);
			return await GetPlangWebElements(elements);
		}

		public async Task<(List<PlangWebElement>?, IError?)> GetElementsInsideElement(string elementName, IElementHandle element)
		{
			if (element == null) return (null, new ProgramError("You must send in element to look inside", goalStep, function));

			var page = await GetPage();
			var elements = await element.QuerySelectorAllAsync(elementName);

			return (await GetPlangWebElements(elements), null);
		}

		public async Task<string?> FindElementAndExtractAttribute(string attribute, string? cssSelector = null, PlangWebElement? element = null)
		{

			var page = await GetPage();

			IElementHandle? e;
			if (element != null)
			{
				e = await element.WebElement.QuerySelectorAsync(cssSelector);
			}
			else
			{
				cssSelector = await GetCssSelector(cssSelector);
				e = await page.QuerySelectorAsync(cssSelector);
			}
			if (e == null) return null;

			return await e.GetAttributeAsync(attribute);

		}

		[Description("When cssSelector is null, all html is retrieved from page. outputFormat=html|md")]
		public async Task<(string?, IError?)> ExtractContent(string? cssSelector = null, PlangWebElement? element = null, string outputFormat = "html")
		{
			var page = await GetPage();

			string html;
			if (string.IsNullOrWhiteSpace(cssSelector))
			{
				html = await page.ContentAsync();
			}
			else
			{
				cssSelector = await GetCssSelector(cssSelector);
				var selectorElement = await page.QuerySelectorAsync(cssSelector);
				if (selectorElement == null)
				{
					return (null, new ProgramError($"{cssSelector} could not be found on page", Key: "CssSelectorNotFound"));
				}
				html = await selectorElement.InnerHTMLAsync();
			}

			outputFormat = outputFormat.TrimStart('.');
			if (outputFormat == "md")
			{
				var htmlDoc = new HtmlDocument();
				htmlDoc.LoadHtml(html);
				foreach (var node in htmlDoc.DocumentNode.DescendantsAndSelf())
				{
					if (node.NodeType == HtmlNodeType.Element)
					{
						HtmlNode prev = node.PreviousSibling;
						HtmlNode next = node.NextSibling;

						if (prev != null && prev.NodeType == HtmlNodeType.Text && node.NodeType == HtmlNodeType.Element)
							prev.InnerHtml = prev.InnerHtml.TrimEnd() + " ";

						if (next != null && next.NodeType == HtmlNodeType.Text)
							next.InnerHtml = " " + next.InnerHtml.TrimStart();
					}
				}


				var config = new ReverseMarkdown.Config
				{
					// Include the unknown tag completely in the result (default as well)
					UnknownTags = ReverseMarkdown.Config.UnknownTagsOption.Bypass,
					// generate GitHub flavoured markdown, supported for BR, PRE and table tags
					GithubFlavored = true,
					// will ignore all comments
					RemoveComments = true,
					// remove markdown output for links where appropriate
					SmartHrefHandling = true,
				};
				var converter = new ReverseMarkdown.Converter(config);
				html = converter.Convert(htmlDoc.DocumentNode.OuterHtml);
			}

			SetCssSelector(cssSelector);
			return (html, null);
		}
		public async Task SwitchTab(int tabIndex)
		{
			await GetPage(tabIndex);
		}


		public async Task<Uri> GetUriFromPage(int? tabIndex = null)
		{
			var page = await GetPage(idx: tabIndex ?? -1);
			return new Uri(page.Url);
		}

		public async Task AddDefaultRequestHeader(Dictionary<string, object> headers)
		{
			var browserInstance = await GetBrowserInstance();
			await browserInstance.Browser.SetExtraHTTPHeadersAsync(headers.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.ToString()!));
		}

		[Description("keys of the header, find by value where operation (startwith|endwith|equals|contains), request object can be null, will use the pages request")]
		public async Task<(object?, IError?)> GetRequestHeaders(List<string>? keys = null, string keyOperator = "equals", string? value = null, string? valueOperator = "contains")
		{
			Dictionary<string, string> headers;
			var request = data.Request;

			if (request == null)
			{
				return (null, new ProgramError("Could not find a request object. Have you loaded a page?", goalStep, function, FixSuggestion: "Call `- navigate to example.org` before getting headers"));
			}

			headers = request.Headers;
			var dict = OperatorHelper.ApplyOperator(headers, keys, keyOperator, value, valueOperator);
			if (keys != null && keys.Count == 1 && dict != null && dict.Count == 1)
			{
				return (dict.FirstOrDefault().Value, null);
			}
			return (dict, null);

		}

		[Description("key of the header, find by value where operation (startwith|endwith|equals|contains), request object can be null, will use the pages request")]
		public async Task<(object?, IError?)> GetResponseHeaders(List<string>? keys = null, string keyOperator = "equals", string? value = null, string? valueOperator = "contains")
		{
			Dictionary<string, string> headers;
			var response = data.Response;

			if (response == null)
			{
				return (null, new ProgramError("Could not find a response object. Have you loaded a page?", goalStep, function, FixSuggestion: "Call `- navigate to example.org` before getting headers"));
			}

			var dict = OperatorHelper.ApplyOperator(response.Headers, keys, keyOperator, value, valueOperator);
			if (keys != null && keys.Count == 1 && dict != null && dict.Count == 1) {
				return (dict.FirstOrDefault().Value, null);
			}
			return (dict, null);
		}

		public async Task Wait(int milliseconds = 1000)
		{
			await Task.Delay(milliseconds);
		}

		[Description("Runs javascript inside the open page, in the browser, and returns what the script returns. e.g. 'run javascript \"document.title\" in the browser, write to %title%'. Not the same as [ui] execute javascript, which sends script to the user's browser through the webserver.")]
		public async Task<object?> EvaluateJavascript(string script, int waitAfterInMilliseconds = 0)
		{
			var page = await GetPage();
			var result = await page.EvaluateAsync<object?>(script);
			if (waitAfterInMilliseconds > 0) await Task.Delay(waitAfterInMilliseconds);
			return result;
		}

		public async Task<IError?> TakeScreenshotOfWebsite(string saveToPath, bool overwrite = false, string? cssSelector = null)
		{
			if (string.IsNullOrWhiteSpace(saveToPath))
			{
				return new ProgramError("The path where to save the screenshot cannot be empty", goalStep, function);
			}

			var absolutePath = GetPath(saveToPath);
			var folderPath = Path.GetDirectoryName(absolutePath);
			if (!fileSystem.Directory.Exists(folderPath))
			{
				fileSystem.Directory.CreateDirectory(folderPath);
			}

			if (!overwrite && fileSystem.File.Exists(absolutePath))
			{
				return new ProgramError("File exists and will not be overwritten.", goalStep, function, FixSuggestion: $"Rewrite your step to include that you want to overwrite the file, e.g. `- {goalStep.Text}, overwrite`");
			}

			var page = await GetPage();
			if (cssSelector != null)
			{
				var element = await page.QuerySelectorAsync(cssSelector);
				if (element == null)
				{
					return new ProgramError($"The element {cssSelector} could not be found on page.", goalStep, function);
				}
				await element.ScreenshotAsync(new ElementHandleScreenshotOptions() { Path = absolutePath });
			}
			else
			{
				await page.ScreenshotAsync(new PageScreenshotOptions() { Path = absolutePath });
			}


			return null;
		}

		private string ConvertKeyCommand(string value)
		{
			if (value == "\\t") return "\t";
			if (value == "\\r") return "\r";
			if (value == "\\n") return "\n";
			return value;
		}




		// A folder, not the name of a profile Chrome already has: "/.db/browser" or "profiles/agent".
		private static bool LooksLikeAPath(string profileName)
		{
			if (string.IsNullOrWhiteSpace(profileName)) return false;
			return profileName.Contains('/') || profileName.Contains('\\');
		}

		private static bool HasUserAgentArgument(Dictionary<string, object>? argumentOptions)
		{
			return argumentOptions != null
				&& argumentOptions.Any(p => p.Key.TrimStart('-').Equals("user-agent", StringComparison.OrdinalIgnoreCase) && p.Value != null);
		}

		// Playwright's --enable-automation puts "Chrome is being controlled by automated test software" over the page.
		private static readonly string[] IgnoredDefaultArguments = ["--enable-automation"];

		// A switch the step sets to false is left out, also one Playwright gives the browser by itself,
		// e.g. {"--disable-popup-blocking": false}.
		private static string[] LeftOutArguments(Dictionary<string, object>? argumentOptions)
		{
			var left = (argumentOptions ?? []).Where(p => p.Value is false || "false".Equals(p.Value?.ToString(), StringComparison.OrdinalIgnoreCase)).Select(p => p.Key);
			return IgnoredDefaultArguments.Concat(left).ToArray();
		}

		// With this switch navigator.webdriver is false, as in a browser a person started.
		private const string NoWebDriverArgument = "--disable-blink-features=AutomationControlled";

		private static readonly ConcurrentDictionary<(string?, string?, bool), string> userAgents = new();

		/// <summary>
		/// The browser's own user agent with "plang/version" after it. Without the "Headless" a headless browser writes in it.
		/// The user agent has to be given when the browser starts, so the first start of a browser asks it for it in a headless
		/// one. It is the same program as the one about to start: the headless shell for headless, the full Chromium otherwise.
		/// It opens no page from outside, so it does not need the sandbox.
		/// </summary>
		private static async Task<string> GetUserAgent(IPlaywright playwright, string? executablePath, string? channel, bool headless, TimeSpan startTimeout)
		{
			if (userAgents.TryGetValue((executablePath, channel, headless), out var userAgent)) return userAgent;

			var options = new BrowserTypeLaunchOptions
			{
				ExecutablePath = executablePath,
				Channel = channel ?? (headless || executablePath != null ? null : "chromium"),
				ChromiumSandbox = false
			};
			await using var browser = await playwright.Chromium.LaunchAsync(options).WaitAsync(startTimeout);
			var page = await browser.NewPageAsync().WaitAsync(startTimeout);
			var own = await page.EvaluateAsync<string>("navigator.userAgent").WaitAsync(startTimeout);

			userAgent = $"{own.Replace("HeadlessChrome/", "Chrome/")} plang/{PlangHelper.GetVersion()}";
			userAgents[(executablePath, channel, headless)] = userAgent;
			return userAgent;
		}

		private string GetChromeProfileFolder(string profileName)
		{
			string localStatePath = fileSystem.Path.Join(GetChromeUserDataDir(), "Local State");

			string localStateContent = File.ReadAllText(localStatePath);
			JObject localStateJson = JObject.Parse(localStateContent);

			var profileInfo = localStateJson["profile"]?["info_cache"];
			if (profileInfo == null)
			{
				throw new InvalidOperationException("Profile info not found in Local State file.");
			}

			foreach (JToken profile in profileInfo)
			{
				var property = profile as JProperty;
				if (property == null) continue;


				string? name = property.Value["name"]?.ToString();

				if (string.Equals(profileName, name, StringComparison.OrdinalIgnoreCase))
				{
					return property.Name;
				}
			}

			throw new InvalidOperationException("Profile info not found in Local State file.");
		}
		private BrowserTypeLaunchOptions GetChromeIcognitoOptions(bool headless, bool kioskMode, Dictionary<string, object>? argumentOptions, bool hideTestingMode)
		{
			BrowserTypeLaunchOptions options = new BrowserTypeLaunchOptions();
			options.Headless = headless;
			options.ChromiumSandbox = ChromiumSandbox;
			options.IgnoreDefaultArgs = LeftOutArguments(argumentOptions);
			List<string> args = new();
			if (hideTestingMode)
			{
				args.Add(NoWebDriverArgument);
			}
			if (kioskMode)
			{
				args.Add("--kiosk");
			}
			if (argumentOptions != null)
			{
				args.AddRange(argumentOptions.Select(ToBrowserArgument).OfType<string>());
			}
			options.Args = args.ToArray();
			return options;
		}

		// A switch with a value is "--name=value". One without ("--disable-gpu", given as empty or true) is the name alone;
		// "--disable-gpu=" or "--disable-gpu=True" is not the switch Chromium knows. A switch set to false is left out.
		private static string? ToBrowserArgument(KeyValuePair<string, object> argument)
		{
			var value = argument.Value;
			if (value is bool flag) return flag ? argument.Key : null;
			var text = value?.ToString();
			if (string.IsNullOrEmpty(text) || text.Equals("true", StringComparison.OrdinalIgnoreCase)) return argument.Key;
			if (text.Equals("false", StringComparison.OrdinalIgnoreCase)) return null;
			return argument.Key + "=" + text;
		}

		private BrowserTypeLaunchPersistentContextOptions GetChromeOptionsPersistent(bool headless, bool kioskMode, Dictionary<string, object>? argumentOptions, bool hideTestingMode)
		{
			var options = new BrowserTypeLaunchPersistentContextOptions();
			options.Headless = headless;
			options.ChromiumSandbox = ChromiumSandbox;
			options.IgnoreDefaultArgs = LeftOutArguments(argumentOptions);
			// A window a person sees: the page fills it and follows it when it is resized. Playwright's default viewport
			// (1280x720) holds the page at that size, and resizes a kiosk window to fit it, which takes it out of kiosk.
			if (!headless) options.ViewportSize = ViewportSize.NoViewport;

			List<string> args = new();

			if (hideTestingMode)
			{
				args.Add(NoWebDriverArgument);
			}
			if (kioskMode)
			{
				args.Add("--kiosk");
				options.ViewportSize = ViewportSize.NoViewport;
			}
			if (argumentOptions != null)
			{
				args.AddRange(argumentOptions.Select(ToBrowserArgument).OfType<string>());
			}
			options.Args = args.ToArray();
			return options;
		}

		/// <summary>
		/// Downloads the browser build this Playwright version needs, with the Playwright driver that ships with the runtime
		/// (.playwright next to plang.dll), into the browser folder Playwright uses (PLAYWRIGHT_BROWSERS_PATH or ~/.cache/ms-playwright).
		/// </summary>
		private async Task InstallBrowser(params string[] browsers)
		{
			logger.LogWarning("The browser for Playwright is not installed, installing {Browsers}", string.Join(", ", browsers));
			int exitCode = await Task.Run(() => Microsoft.Playwright.Program.Main(["install", .. browsers]));
			if (exitCode != 0) logger.LogWarning("Installing {Browsers} for Playwright ended with exit code {ExitCode}", string.Join(", ", browsers), exitCode);
		}

		private async Task<IBrowserContext> GetChromeDriver(IPlaywright playwright, bool headless, string profileName,
			bool kioskMode, Dictionary<string, object>? argumentOptions, bool hideTestingMode, string? executablePath, TimeSpan startTimeout, int errorCount = 0)
		{
			string? userProfile = null;

			// A browser program the step names (executablePath) is used as it is, and nothing is downloaded when it is missing.
			bool mayInstall = executablePath == null && errorCount < 2;

			// A profileName written as a path is the folder the profile lives in, and the browser is
			// launched straight into it with the bundled chromium. The branch below it needs Chrome
			// installed on the machine: it reads Chrome's own Local State to find a named profile and
			// copies that profile out, which there is nothing to do on a server or in a container.
			//
			// This is what makes an identity last. plang's identity is a key the page holds in the
			// browser's IndexedDB, so a browser launched into a fresh temporary profile is a new
			// anonymous visitor every time and can never reach a page that requires a signed in user.
			// Point this at a folder that survives, e.g. one under the app's data folder, and the
			// identity is still there on the next call and after a restart.
			if (LooksLikeAPath(profileName))
			{
				var dir = GetPath(profileName);
				if (!fileSystem.Directory.Exists(dir)) fileSystem.Directory.CreateDirectory(dir);

				var pathOptions = GetChromeOptionsPersistent(headless, kioskMode, argumentOptions, hideTestingMode);
				pathOptions.ExecutablePath = executablePath;
				if (!HasUserAgentArgument(argumentOptions))
				{
					pathOptions.UserAgent = await GetUserAgent(playwright, executablePath, null, headless, startTimeout);
				}
				logger.LogDebug($"Using persistent browser profile at {dir}");
				// WaitAsync: playwright's own launch timeout does not cover the wait for the profile's first page.
				return await playwright.Chromium.LaunchPersistentContextAsync(dir, pathOptions).WaitAsync(startTimeout);
			}

			if (profileName.Equals("default", StringComparison.OrdinalIgnoreCase))
			{
				userProfile = GetChromeUserDataDir();
				logger.LogDebug($"Using user path: {userProfile}");
			}
			else if (!string.IsNullOrEmpty(profileName))
			{
				userProfile = GetChromeProfileFolder(profileName);
				logger.LogDebug($"Using user path: {userProfile}");
			}

			IBrowserContext browser;
			if (userProfile == null)
			{
				var options = GetChromeIcognitoOptions(headless, kioskMode, argumentOptions, hideTestingMode);
				options.ExecutablePath = executablePath;
				try
				{
					options.DownloadsPath = fileSystem.Path.Join(fileSystem.RootDirectory, "Downloads");
					var chromium = await playwright.Chromium.LaunchAsync(options).WaitAsync(startTimeout);
					var contextOptions = new BrowserNewContextOptions();
					if (kioskMode || !headless) contextOptions.ViewportSize = ViewportSize.NoViewport;
					if (!HasUserAgentArgument(argumentOptions))
					{
						contextOptions.UserAgent = await GetUserAgent(playwright, executablePath, null, headless, startTimeout);
					}

					browser = await chromium.NewContextAsync(contextOptions).WaitAsync(startTimeout);

				}
				catch (PlaywrightException pe)
				{
					if (mayInstall && pe.Message.Contains("Executable doesn't exist"))
					{
						await InstallBrowser("chromium", "chromium-headless-shell");

						return await GetChromeDriver(playwright, headless, profileName, kioskMode, argumentOptions, hideTestingMode, executablePath, startTimeout, ++errorCount);
					}
					throw;
				}
			}
			else
			{
				try
				{
					var options = GetChromeOptionsPersistent(headless, kioskMode, argumentOptions, hideTestingMode);
					var tempProfileFolder = GetPath("/.chrome");
					var profileTemp = Path.Join(tempProfileFolder, userProfile);


					var path = GetChromeUserDataDir();
					var profileDir = Path.Join(path, userProfile);
					CopyDirectory(profileDir, profileTemp);


					if (executablePath != null) options.ExecutablePath = executablePath;
					else options.Channel = "chrome";
					//options.Args = options.Args!.Append($"--user-data-dir={path}");
					options.Args = options.Args!.Append($"--profile-directory={userProfile}");

					if (!HasUserAgentArgument(argumentOptions))
					{
						options.UserAgent = await GetUserAgent(playwright, executablePath, options.Channel, headless, startTimeout);
					}

					browser = await playwright.Chromium.LaunchPersistentContextAsync(tempProfileFolder, options).WaitAsync(startTimeout);

				}
				catch (PlaywrightException pe)
				{
					if (mayInstall && pe.Message.Contains("Executable doesn't exist"))
					{
						await InstallBrowser("chrome");

						return await GetChromeDriver(playwright, headless, profileName, kioskMode, argumentOptions, hideTestingMode, executablePath, startTimeout, ++errorCount);
					}
					throw;
				}
			}

			browser.Close += async (object? sender, IBrowserContext e) =>
			{
				//await CloseBrowser();
				int i = 0;
			};
			return browser;
		}

		private void CopyDirectory(string sourceDir, string targetDir)
		{
			var source = new DirectoryInfo(sourceDir);
			if (!source.Exists)
				throw new DirectoryNotFoundException($"Source directory does not exist: {sourceDir}");

			fileSystem.Directory.CreateDirectory(targetDir);

			foreach (var file in source.GetFiles("*", SearchOption.AllDirectories))
			{
				var relativePath = Path.GetRelativePath(source.FullName, file.FullName);
				var destFile = Path.Combine(targetDir, relativePath);
				fileSystem.Directory.CreateDirectory(Path.GetDirectoryName(destFile)!);
				if (!fileSystem.File.Exists(destFile))
				{
					file.CopyTo(destFile, false);
				}
			}
		}
		private bool IsUrlMatch(string pageUrl, string? eventUrl)
		{
			if (eventUrl == null) return false;

			string cleanPageUrl = CleanUrl(pageUrl);
			string cleanEventUrl = CleanUrl(eventUrl);

			return (cleanPageUrl.Equals(cleanEventUrl, StringComparison.OrdinalIgnoreCase));
		}

		private string CleanUrl(string url)
		{
			return url.Replace("http://", "").Replace("https://", "").TrimEnd('/');
		}

		private void BindEventsToPage(IPage page, string pageUrl, GoalToCallInfo? onRequest = null, GoalToCallInfo? onResponse = null, GoalToCallInfo? onWebsocketReceived = null, GoalToCallInfo? onWebsocketSent = null,
			GoalToCallInfo? onConsoleOutput = null, GoalToCallInfo? onWorker = null, GoalToCallInfo? onDialog = null, GoalToCallInfo? onLoad = null,
			GoalToCallInfo? onDOMLoad = null, GoalToCallInfo? onFileChooser = null, GoalToCallInfo? onIFrameLoad = null, GoalToCallInfo? onDownload = null)
		{
			var callGoal = programFactory.GetProgram<CallGoalModule.Program>(goalStep);

			page.Console += async (object? sender, IConsoleMessage e) =>
			{
				if (IsUrlMatch(pageUrl, e.Page?.Url))
				{
					data.Console = e;
				}
				if (onConsoleOutput != null)
				{
					await RunEventGoal(callGoal, onConsoleOutput, new() { ["!sender"] = sender, ["!console"] = e });
				}
			};


			page.Request += async (object? sender, IRequest e) =>
			{
				if (IsUrlMatch(pageUrl, e.Url))
				{
					data.Request = e;
				}

				if (onRequest != null)
				{
					await RunEventGoal(callGoal, onRequest, new() { ["!sender"] = sender, ["!request"] = WebCrawlerHelper.GetRequest(e), ["!" + e.GetType().FullName] = e });
				}
			};


			page.Response += async (object? sender, Microsoft.Playwright.IResponse e) =>
			{
				if (IsUrlMatch(pageUrl, e.Url))
				{
					data.Response = e;
				}

				if (onResponse != null)
				{
					var response = await WebCrawlerHelper.GetResponse(e);
					if (response == null) return;

					await RunEventGoal(callGoal, onResponse, new() { ["!sender"] = sender, ["!response"] = response });
				}
			};



			if (onWebsocketReceived != null || onWebsocketSent != null)
			{
				page.WebSocket += (object? sender, IWebSocket e) =>
				{
					if (onWebsocketReceived != null)
					{
						e.FrameReceived += async (object? sender, IWebSocketFrame e) =>
						{
							await RunEventGoal(callGoal, onWebsocketReceived, new() { ["!sender"] = sender, ["!websocket"] = e });
						};
					}
					if (onWebsocketSent != null)
					{
						e.FrameSent += async (object? sender, IWebSocketFrame e) =>
						{
							await RunEventGoal(callGoal, onWebsocketSent, new() { ["!sender"] = sender, ["!websocket"] = e });
						};
					}


				};
			}

			if (onWorker != null)
			{
				page.Worker += async (object? sender, IWorker e) =>
				{
					await RunEventGoal(callGoal, onWorker, new() { ["!sender"] = sender, ["!worker"] = e });
				};
			}



			page.Dialog += async (object? sender, IDialog e) =>
			{
				if (IsUrlMatch(pageUrl, e.Page?.Url))
				{
					var dialogs = data.Dialogs ?? new();
					dialogs.Add(e);
					data.Dialogs = dialogs;
				}
				if (onDialog != null)
				{
					await RunEventGoal(callGoal, onDialog, new() { ["!sender"] = sender, ["!dialog"] = e });
				}
			};

			if (onLoad != null)
			{
				page.Load += async (object? sender, IPage e) =>
				{
					await RunEventGoal(callGoal, onLoad, new() { ["!sender"] = sender, ["!page"] = e });
				};
			}

			if (onDOMLoad != null)
			{
				page.DOMContentLoaded += async (object? sender, IPage e) =>
				{
					await RunEventGoal(callGoal, onDOMLoad, new() { ["!sender"] = sender, ["!page"] = e });
				};
			}


			page.FileChooser += async (object? sender, IFileChooser e) =>
			{

				if (IsUrlMatch(pageUrl, e.Page.Url))
				{
					data.FileChooser = e;
				}

				if (onFileChooser != null)
				{
					await RunEventGoal(callGoal, onFileChooser, new() { ["!sender"] = sender, ["!filechooser"] = e });
				}
			};

			if (onIFrameLoad != null)
			{
				page.FrameNavigated += async (object? sender, IFrame e) =>
				{
					await RunEventGoal(callGoal, onIFrameLoad, new() { ["!sender"] = sender, ["!iframe"] = e });
				};
			}

			page.Download += (object? sender, IDownload e) =>
			{
				if (IsUrlMatch(pageUrl, e.Page.Url))
				{
					data.Download = e;
				}
			};

			if (data.BrowserInstance != null) SetBrowserGoals(data.BrowserInstance, onDownload, null);
		}

		// The goals that belong to the whole browser, whichever of its tabs it happens in.
		private void SetBrowserGoals(BrowserInstance browser, GoalToCallInfo? onDownload, GoalToCallInfo? onClose)
		{
			if (onDownload != null)
			{
				var callGoal = programFactory.GetProgram<CallGoalModule.Program>(goalStep);
				browser.OnDownload = download => RunEventGoal(callGoal, onDownload, new() { ["!sender"] = download.Page, ["!download"] = download });
			}
			if (onClose != null) KeepUntilClosed(browser, onClose);
		}

		// `on close`: the app runs until the browser is closed, by the user or a step, and the goal is called then.
		private void KeepUntilClosed(BrowserInstance browser, GoalToCallInfo onClose)
		{
			var callGoal = programFactory.GetProgram<CallGoalModule.Program>(goalStep);
			var registry = IncomingCall.RootEngine(engine).KeepAliveRegistry;
			registry.Add(BrowserKeepAliveKind, BrowserKeepAliveKind, browser);
			browser.KeepUntilClosed(async () =>
			{
				try
				{
					await RunEventGoal(callGoal, onClose, new());
				}
				finally
				{
					registry.Remove(browser, BrowserKeepAliveKind, dispose: false);
				}
			});
		}

		private const string BrowserKeepAliveKind = "Browser";

		[Description("Save a file the browser downloaded, in the goal of `on download call X`, e.g. `save download %!download% to \"downloads/%!download.SuggestedFilename%\"`. It waits until the download has finished and returns the path. A download that is not saved is deleted when the browser closes")]
		[PLang.Attributes.Example("save download %!download% to \"downloads/%!download.SuggestedFilename%\", write to %file%", "download=\"%!download%\", path=\"downloads/%!download.SuggestedFilename%\", ReturnValues = %file%")]
		public async Task<(string? Path, IError? Error)> SaveDownload(object download, string path)
		{
			if (download is not IDownload file)
			{
				return (null, new ProgramError("This is not a download of the browser. %!download% is one, in the goal of `on download call X`", goalStep, function));
			}

			// Playwright writes the file itself, so the app's access is checked here.
			var target = System.IO.Path.GetFullPath(fileSystem.ValidatePath(GetPath(path)));
			await file.SaveAsAsync(target);

			var failure = await file.FailureAsync();
			if (failure != null) return (null, new ProgramError($"The download of {file.SuggestedFilename} failed: {failure}", goalStep, function));
			return (target, null);
		}

		// A browser event fires many times, and several at once, so each call gets its own copy of the goal's parameters
		// with the event's values added. The handler runs on Playwright's event thread where no step waits for it, and an
		// exception there ends the process, so an error is logged.
		private async Task RunEventGoal(CallGoalModule.Program callGoal, GoalToCallInfo goalToCall, Dictionary<string, object?> values)
		{
			try
			{
				var parameters = new Dictionary<string, object?>(goalToCall.Parameters);
				foreach (var value in values) parameters[value.Key] = value.Value;

				var call = new GoalToCallInfo(goalToCall.Name, parameters) { Path = goalToCall.Path };
				var result = await callGoal.RunGoal(call, isolated: true);
				if (result.Error != null)
				{
					logger.LogError("Browser event goal {Goal} failed, {Key}: {Message}\n{Error}", goalToCall.Name, result.Error.Key, result.Error.Message, result.Error.ToString());
				}
			}
			catch (Exception ex)
			{
				logger.LogError(ex, "Browser event goal {Goal} failed", goalToCall.Name);
			}
		}

		private void ThrowIfDisposed()
		{
			if (this.disposed)
			{
				throw new ObjectDisposedException(this.GetType().FullName);
			}
		}
	}
}
