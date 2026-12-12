# WebViewModule

Hint: `[webview]`  
Type: `PLang.Modules.WebViewModule.Program`

The app's own screen: a window showing the app's html page, with web views (a browser inside the page, e.g. the tabs of a browser app) drawn inside elements of that page. Use for `open screen`, for any step about a view or tab on the screen, for the page's messages and for running script on the screen. Not for automating or scraping a website in a browser (WebCrawlerModule), and not for answering web requests (webserver)

## Methods

### AnswerView

```
AnswerView(Object request, Boolean allow, String text = null) : object
```

Answers %!request% of onRequest, or refuses %!window% of onNewWindow. allow=true|false. text is the answer to a prompt dialog


Examples:

- allow %!request% => request="%!request%", allow=true
- refuse %!window% => request="%!window%", allow=false

### ClearViewData

```
ClearViewData(String view) : object
```

Deletes the cookies, cache and storage of the view's profile


### CloseScreen

```
CloseScreen(Object screen = null) : object
```

Closes the app's screen and its views

- `screen` *Object*, default `null` — The screen `open screen` wrote, e.g. %!app.desktop%. null for the app's screen

### CloseView

```
CloseView(String view) : object
```

Closes the view, tab


### FocusView

```
FocusView(String view) : object
```

Gives the view the keyboard


### ListViews

```
ListViews(Object screen = null) : List<ViewState>
```

The views open on the screen, each with Name, Url, Title, CanGoBack and CanGoForward, as %!view%

- `screen` *Object*, default `null` — The screen `open screen` wrote, e.g. %!app.desktop%. null for the app's screen

Examples:

- list views of %!app.desktop%, write to %views% => screen="%!app.desktop%", ReturnValues = %views%

### NavigateView

```
NavigateView(String view, String url) : object
```

Loads url in the view named view


### OpenScreen

```
OpenScreen(String page, Boolean fullScreen = False, Int32 width = 0, Int32 height = 0, PLang.Models.GoalToCallInfo onMessage = null, PLang.Models.GoalToCallInfo onClose = null, String runAsUser = null, String dataFolder = /.screen, String browserPath = null, String windowClass = null, String title = null, String icon = null, List<String> browserArguments = null) : PLang.Modules.WebViewModule.AppScreen
```

Opens the app's screen: a window showing the html file at page, e.g. "ui/screen.html", with the files in its folder. Scripts must be in files of their own, inline scripts do not run. The page calls window.plang.send(value) and the goal in onMessage gets it as %!message%. width and height are the window's size, fullScreen covers the display. runAsUser is the system user the browser runs as, needed when the app runs as root: 'run as user "web"'. dataFolder holds what the browser keeps between runs. browserPath is the Chromium program to use, empty for the machine's own. windowClass is the class the window manager and the taskbar know the window by (X11 WM_CLASS, Wayland app id), e.g. 'window class "plangos"'. title is the window's name, used until the page has a <title>; icon is a png file, the window's icon. browserArguments are command line switches added to the browser's own, e.g. ['--disable-gpu']. The app keeps running until the window is closed, then onClose is called. Returns the screen (Page, IsOpen), which later steps can name: take a screenshot of it, run script on it, list its views, close it

- `page` *String*
- `fullScreen` *Boolean*, default `False`
- `width` *Int32*, default `0`
- `height` *Int32*, default `0`
- `onMessage` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onClose` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `runAsUser` *String*, default `null`
- `dataFolder` *String*, default `/.screen`
- `browserPath` *String*, default `null`
- `windowClass` *String*, default `null`
- `title` *String*, default `null`
- `icon` *String*, default `null`
- `browserArguments` *List<String>*, default `null`

Examples:

- open screen "ui/screen.html", write to %!app.desktop% => page="ui/screen.html", ReturnValues = %!app.desktop%
- open screen "ui/screen.html", full screen, run as user "web", on message call goal PageMessage, on close call goal ScreenClosed => page="ui/screen.html", fullScreen=true, runAsUser="web", onMessage=PageMessage, onClose=ScreenClosed
- open screen "ui/screen.html", browser arguments ["--disable-gpu"] => page="ui/screen.html", browserArguments=["--disable-gpu"]
- open screen "ui/screen.html", window class "plangos", title "plangOS", icon "ui/icon.png" => page="ui/screen.html", windowClass="plangos", title="plangOS", icon="ui/icon.png"

### OpenView

```
OpenView(String name, String element, String url = null, String profile = null, Object newWindow = null, PLang.Models.GoalToCallInfo onNavigate = null, PLang.Models.GoalToCallInfo onLoad = null, PLang.Models.GoalToCallInfo onNewWindow = null, PLang.Models.GoalToCallInfo onRequest = null, PLang.Models.GoalToCallInfo onDownload = null, PLang.Models.GoalToCallInfo onClose = null) : object
```

Opens a web view named name inside the element of the screen's page found by the css selector element, and loads url. The view fills the element. Views with the same profile share cookies and storage, kept between runs, without a profile nothing is kept. newWindow is %!window% from onNewWindow, the view then is that window. The goals get %!view% (Name, Url, Title, CanGoBack, CanGoForward, Error). onNavigate: the address changed. onLoad: the page has loaded, or failed (%!view.Error%). onNewWindow: the page asks for a new window, %!window% (Id, View, Url), refused without the goal. onRequest: the page asks for a permission or shows a dialog, %!request% (View, Kind, Url, Text), refused without the goal. onDownload: a file has been downloaded, %!download% (View, FileName, Url, Path), downloads are refused without the goal

- `name` *String*
- `element` *String*
- `url` *String*, default `null`
- `profile` *String*, default `null`
- `newWindow` *Object*, default `null`
- `onNavigate` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onLoad` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onNewWindow` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onRequest` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onDownload` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onClose` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)

Examples:

- open view "tab1" in "#web", url https://mbl.is, profile "web", on navigate call goal Navigated, on download call goal Downloaded => name="tab1", element="#web", url="https://mbl.is", profile="web", onNavigate=Navigated, onDownload=Downloaded
- open view %tab% in "#%tab%" from %!window% => name="%tab%", element="#%tab%", newWindow="%!window%"

### ReloadView

```
ReloadView(String view) : object
```


### RunScreenScript

```
RunScreenScript(String script, String view = null, Object screen = null) : Object
```

Runs javascript on the screen's page, or inside the view named view, and returns what it returns. e.g. 'run script "document.title" in view "tab1", write to %title%', 'run script "showChat()" on the screen'

- `script` *String*
- `view` *String*, default `null`
- `screen` *Object*, default `null` — The screen `open screen` wrote, e.g. %!app.desktop%. null for the app's screen

### StartRecording

```
StartRecording(String kind = both, PLang.Models.GoalToCallInfo onChunk = null, Int32 chunkMilliseconds = 250) : object
```

Records the machine's camera, microphone or both (kind: camera, microphone or both) and streams it to the goal in onChunk, a part every chunkMilliseconds (default 250). The goal gets %!chunk%: Kind, MimeType, Index (from 0), Data (base64) and IsLast (the end, with no data); the parts in order make the file (webm). The recording runs until `stop recording`, or the screen closes. The first use asks the person for the device through the browser, the screen's page is allowed by the app

- `kind` *String*, default `both`
- `onChunk` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `chunkMilliseconds` *Int32*, default `250`

Examples:

- start recording microphone, on chunk call goal Heard => kind="microphone", onChunk=Heard
- start recording camera and microphone, every 500 ms, on chunk call goal Frame => kind="both", chunkMilliseconds=500, onChunk=Frame

### StopRecording

```
StopRecording() : object
```

Stops the recording of the camera and microphone. The goal of the recording gets a last chunk (IsLast)


### StopView

```
StopView(String view) : object
```

Stops the loading of the view


### TakeScreenshot

```
TakeScreenshot(String view = null, String element = null, Object screen = null) : Byte[]
```

Takes a screenshot of the screen, what its views show included, and returns it as png bytes. view: only that view. element: only that element of the screen's page (css selector)

- `view` *String*, default `null`
- `element` *String*, default `null`
- `screen` *Object*, default `null` — The screen `open screen` wrote, e.g. %!app.desktop%. null for the app's screen

Examples:

- take screenshot of the screen, write to %png% =>
- take screenshot of element "#w-bot" on the screen, write to %png% => element="#w-bot"
- take screenshot of view "a", write to %png% => view="a"
- take screenshot of %!app.desktop%, write to %png% => screen="%!app.desktop%"

### TypeIntoView

```
TypeIntoView(String view, String text) : object
```

Types text into the field that has focus in the view


### ViewBack

```
ViewBack(String view) : object
```

Goes back one page in the view's history


### ViewForward

```
ViewForward(String view) : object
```

Goes forward one page in the view's history


