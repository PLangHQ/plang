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

Each call of an event goal of the screen (`on message`, `on request`, `on close` and the others) has its own copy of the
variables, so events that come close together do not overwrite each other. A variable the event goal sets is not seen by
other calls or by the goal that opened the screen; keep what must be shared in the database or a setting.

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
A page's request for the location (`Kind` geolocation) or the camera and microphone (`Kind` media; the request does not say which of
the two, the page's own call decides) reaches `on request` too, and is refused until the goal allows it. Tested with the browser's
fake camera: the requests arrive; the real camera, the real microphone and a position were not tried.

Write `[webview]` in front of `allow` and `refuse`: `- [webview] refuse %!request%`, `- [webview] allow %!request%`,
`- [webview] refuse %!window%`. Without it the builder may pick another module, because `refuse` and `allow` are common words.

## The screen as a value

```plang
- open screen "ui/screen.html", write to %!app.desktop%
- take screenshot of %!app.desktop%, write to %png%
- run script "document.title" on %!app.desktop%, write to %title%
- list views of %!app.desktop%, write to %views%
- close %!app.desktop%
```

`open screen` gives the screen: `%!app.desktop.Page%` and `%!app.desktop.IsOpen%`. Each view in `list views` has Name, Url,
Title, CanGoBack and CanGoForward. A step that names no screen ("the screen") works on the app's screen; an app has one.

## A screenshot

```plang
- take screenshot of the screen, write to %png%
- take screenshot of view "a", write to %view%
- take screenshot of element "#w-bot" on the screen, write to %part%
- write %png% to file "screen.png"
```

The result is the bytes of a png of what the screen shows, the web pages in its views included. A view or an element that
is not visible is an error. It is taken by the app through the browser's own pipe; the browser has no debugging port.

## The browser's own switches

`open screen "ui/screen.html", browser arguments ["--disable-gpu"]` adds command line switches to the ones the runtime starts
Chromium with (they come last, so they win). Measured on Xvfb (software drawing, no GPU) with a long, heavy page (large blurred
shadows, backdrop blur) scrolled by wheel events at 60 Hz in a 1255x840 window: the default gave 14.6 frames a second with the gpu
process at 94 % of a core; `--disable-gpu` gave 21.6 and 99 %. `--disable-gpu-compositing`, `--disable-gpu-rasterization`,
`--disable-smooth-scrolling`, `--num-raster-threads=4` and `--disable-software-rasterizer` changed nothing further (19 to 21 frames).
A lighter page scrolled at 60 frames with the gpu process at 30 %. So no switch makes the gpu process cheaper: its cost is
the software drawing of the page's own effects. `--disable-gpu` is the one that helped.

## Recording the camera and the microphone

The screen records the machine's camera and microphone and streams it to a goal, a part at a time:

```plang
Start
- open screen "ui/screen.html"
- start recording microphone, on chunk call goal Heard
/ camera and microphone: `start recording camera and microphone, every 500 ms, on chunk call goal Frame`

Heard
- write %!chunk.Data% to file "heard/%!chunk.Index%.part"

Stop
- stop recording
```

- `%!chunk%`: `Kind` (camera, microphone, both), `MimeType` (webm), `Index` (from 0), `Data` (base64), `IsLast` (the end, no data).
  The goal gets the chunks one at a time, in order, so a goal that appends them to one file makes a playable webm.
  A part is 250 ms unless `every N ms` says otherwise (at least 20).
- `stop recording` ends it, or closing the screen; the goal then gets one last chunk with `IsLast`.
- The app's own `start recording` is the permission: the screen's own page is let use the devices. A page in a view that asks for
  them goes through `on request`. Without a camera or a microphone the step fails with the browser's message.
- Tested with the browser's fake camera and microphone (the parts are in order and are webm). Not tried with real devices.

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

## Where the browser keeps its data, and keeping the logins of another Chromium

- Chromium's `--user-data-dir` is `<data folder>/browser` (`/.screen/browser` by default). Its `Default` folder is the browser's
  own and the views do not use it.
- A view's `profile "web"` is not a Chromium profile folder (no `web/` next to `Default/`). It is a storage partition of the
  screen's app, `persist:web`, and Chromium keeps it under
  `browser/Default/Storage/ext/<id of the screen's app>/<partition>/`, with the cookies in `Cookies` (sqlite), `LocalStorage`,
  `IndexedDB` and `Cache` beside it. The folder of `persist:web` is called `4B5E57F6EB2F` (the name comes from the partition's
  name, the folder above it from the app's id in `screen.json`); the screen's page itself is in `def`. The app's id is the same
  at every run, as long as `screen.json` is.
- A `Default/` of an older Chromium (a whole old user-data-dir) cannot be put in place of that: the views do not read it.
  **The cookies can be moved**, which keeps most logins, and it is tested. Cookies on Linux are encrypted with a key that
  is the same for every `--password-store=basic` browser (the value starts with `v10`), and the screen starts Chromium with
  that flag; an old profile whose cookies start with `v11` used the desktop's keyring and cannot be read. The browser must be
  the same Chromium (the database version, `meta.version`, must be the same: 24 in Chromium 159).
  1. Open the screen once with a view that has the profile, and close it: the folders exist then.
  2. Copy the rows (the app is not running):
     `sqlite3 <partition folder>/Cookies "attach '<old user-data-dir>/Default/Cookies' as o; insert or replace into cookies select * from o.cookies;"`
     (older Chromium keeps the file in `Default/Network/Cookies`).
  3. Open the screen: the runtime gives the folder to the browser's user at every open, and the view sends the cookie.
  Not moved: `LocalStorage` and `IndexedDB`, so a site that keeps its login there asks again.
