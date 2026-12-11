# The app's own screen, with web views

An app can open a window that shows its own html page, and draw web pages inside elements of that page. The web page is
part of your page: you lay it out with your html and css, and your goals decide what happens in it. A browser app builds
its tabs, address bar, history and downloads itself; the rendering engine only draws and reports events.

```plang
Start
- open screen "ui/screen.html", on message call goal Message, on close call goal ScreenClosed
- open view "tab1" in "#web", url mbl.is, profile "web",
    on navigate call goal Navigated, on load call goal Loaded,
    on new window call goal NewTab, on request call goal Request,
    on download call goal Downloaded

Message
- if %message.go% is not empty then
    - navigate view "tab1" to %message.go%

Navigated
- insert into history, url=%!view.Url%
- run script "setAddress(%!view.Url%, %!view.CanGoBack%)" on the screen

NewTab
- set %tab% = "tab2"
- run script "addTab('%tab%')" on the screen
- open view %tab% in "#%tab%" from %!window%

Request
- if %!request.Kind% == "confirm" then call goal AskPerson, else call goal Refuse

Refuse
- [webview] refuse %!request%

Downloaded
- move file %!download.Path% to "download/%!download.FileName%"
```

## The page

`ui/screen.html` is served together with the files in its folder, on the loopback address of the machine: anything on
the machine can read them while the app runs. Keep the page in a folder of its own with only the screen's files in it.
Names starting with a dot (`.db`, `.build`) are never served. Two rules come from the engine:

- Script is in files of its own (`<script src="screen.js"></script>`). Inline scripts and `onclick=` attributes do not run.
- Setting `innerHTML` and the like needs a Trusted Types policy. This one line at the top of your script gives the old
  behaviour: `trustedTypes.createPolicy('default', { createHTML: s => s, createScriptURL: s => s, createScript: s => s });`
  Never put text from a web page (title, address, dialog text) into your page as html.

The page talks to the app with `window.plang.send(value)`, the goal of `on message` gets it as `%!message%`. The app talks to the page with `run script "..." on the screen`. Only your page can send messages: a web
page in a view has no way to the app. A view runs in a browser process of its own, as a top-level page with no parent and no
opener, so `window.plang` is not defined in it and it cannot reach your page; the runtime listens to the screen's page only.

## Views

| Step | |
|---|---|
| `open view "a" in "#element", url x, profile "web"` | draws the view in the element; it fills it |
| `navigate view "a" to x` | |
| `go back in view "a"`, `go forward`, `reload`, `stop` | |
| `focus view "a"`, `type "hello" into view "a"` | the person's keyboard and mouse work by themselves |
| `run script "document.title" in view "a", write to %title%` | |
| `clear data of view "a"` | cookies, cache and storage of its profile |
| `close view "a"` | removing its element from the page closes it too |
| `close screen` | |

Views with the same `profile` share cookies and storage, and they are kept between runs. A view without a profile keeps
nothing. Give each view an element of its own, and move or hide that element with css; moving it to another parent in the DOM closes the view.

## Events

| Goal of | Gets | Without the goal |
|---|---|---|
| `on navigate` | `%!view%`: Name, Url, Title, CanGoBack, CanGoForward, Error | |
| `on load` | `%!view%`, `Error` is set when the page failed to load | |
| `on new window` | `%!window%`: Id, View, Url. `open view .. from %!window%` or `refuse %!window%` | refused |
| `on request` | `%!request%`: View, Kind (pointerLock, alert, confirm, prompt, ...), Url, Text. `allow %!request%` or `refuse %!request%`; for a prompt, `allow %!request%, text "Ada"` is the answer | refused |
| `on download` | `%!download%`: View, FileName, Url, Path | downloads are refused |
| `on close` | `%!view%` | |

A request waits until it is answered, so a goal can ask the person and answer when they click.
Geolocation, camera and microphone requests do not reach `on request` with Chromium 159: the browser refuses them itself.

Write `[webview]` in front of `allow` and `refuse`: `- [webview] refuse %!request%`, `- [webview] allow %!request%`,
`- [webview] refuse %!window%`. Without it the builder may pick another module, because `refuse` and `allow` are common words.

## Running it

- Linux (also under WSL) with a display, X11 or Wayland.
- Chromium: `/usr/bin/chromium` if it is there, else the one plang downloads, or `use browser //path/to/chromium`.
  The screen has been tried with Chromium 159.
- The browser never runs as root. An app that runs as root names the user: `open screen "ui/screen.html", run as user "web"`.
  That user needs to reach the app's folder, the Chromium program and the display. The browser's sandbox needs user
  namespaces allowed.
- When the app runs as root with `run as user "web"`, the browser runs as that user. It must be able to pass through every folder
  from `/` to the app's folder (`chmod o+x` on them; the app's files need not be readable). The runtime gives `.screen/browser`
  and `.screen/downloads` to the user (mode 700) and makes `.screen`, and the folders of the app above it that it passes
  through, passable (`o+x`, not listable), whatever the umask of the process: a service started with `UMask=0077` works.
  `screen.json` stays the app's. The folders from `/` down to the app's own folder are the machine's to make passable.
- The browser keeps its data in `/.screen` (`dataFolder` of the step). The web views' cookies are in it, so do not share it.
- `full screen` asks the window manager or compositor for the whole display; a bare X server has none to ask.

## The window's class, title and icon

```plang
- open screen "ui/screen.html", window class "plangos", title "plangOS", icon "ui/icon.png"
```

- `window class` is what the window manager and the taskbar know the window by: the class of X11's WM_CLASS and the Wayland app id
  (Chromium's `--class`). Give it the name that the app's `.desktop` file has as `StartupWMClass`, and the taskbar groups the
  window under the app's icon.
- `title` is the window's title. **The page's `<title>` does not set it and does not change it**: the window is an installed
  app, and its title is the app's name, which is `title` (`plang` when the step gives none). Show a changing title in your own page.
- `icon` is a png file in the app, drawn in proportion on a transparent square at 16 to 512 pixels (without it the icon is a plain
  green square). Chromium itself gives its window one icon of 32 pixels, which a bigger taskbar (the Windows taskbar of WSLg)
  shows as a generic one, so the runtime also sets `_NET_WM_ICON` on the browser's windows with 16, 24, 32, 48, 64, 96, 128,
  256 and 512 pixels. That needs an X11 display the app can connect to (`DISPLAY`: X11, or XWayland under Wayland); without one
  nothing is set and the icon is the browser's own. The browser keeps the name and the icon from the first install in the data
  folder; a changed `title` or `icon` is installed again at the next `open screen`.
