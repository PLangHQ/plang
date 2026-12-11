# Kiosk browser

A browser that fills the screen with no tabs, address bar or window frame, for a counter or kiosk machine. The browser
steps are in the WebCrawler module ([reference](./modules/reference/WebCrawlerModule.md)); there is no separate browser module.

## The step

```plang
Start
- navigate to "https://example.com/reception", headless: false, kioskMode: true, profileName: "/.db/kiosk",
    close after idle minutes: 70000
```

Check `.build/Start/01. *.pr`: `Function.Name` is `NavigateToUrl` with `kioskMode` `true` and `headless` `false`.

- `kioskMode: true` starts Chromium with `--kiosk` and the page gets the real screen size (since 0.1.19.178). Before that the
  browser opened as a normal window with tabs and an address bar, resized to a 1280x720 page.
- `profileName` written as a path (`/.db/kiosk`) is the folder the browser profile lives in. It keeps cookies and the identity
  the page holds between restarts. A name without `/` looks for a Chrome profile on the machine instead.
- `close after idle minutes` closes the browser after that many minutes with no browser step; the default is 10. A kiosk that
  should stay open sets a large number.
- Later browser steps (`take screenshot`, `click`, `navigate to`) use the same browser; they do not need `kioskMode` again.

Kiosk mode is left by closing the browser (Alt+F4 on Windows).

## What the browser says about itself

- **No "controlled by automated test software" bar** over the page (since 0.1.19.202).
- **The user agent is the browser's own, with `plang/<version>` after it** (since 0.1.19.202), e.g.
  `Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/159.0.0.0 Safari/537.36 plang/0.1.19.202`.
  A web app can tell a plang browser by it. `arguments: --user-agent=...` gives another one.
- **`hide testing mode`** (`hideTestingMode` in the `.pr`) also makes `navigator.webdriver` false, so the page does not
  see that a program drives the browser. It does not get past every bot check, and a headless browser still calls itself
  headless in the `sec-ch-ua` request header.

## The operating system's browser and browser switches

```plang
- navigate to "https://example.com/reception", headless: false, kioskMode: true, profileName: "/.db/kiosk",
    use browser "//usr/bin/chromium", arguments: --ozone-platform=wayland, --disable-gpu
```

- `use browser "<path>"` (`browserPath` in the `.pr`) runs that browser program instead of the Chromium plang downloads.
  Write the path with `//` for the root of the drive (`//usr/bin/chromium`); `/` is the app's folder. Nothing is downloaded
  when it is set; a path that does not exist is the error "executable doesn't exist at /usr/bin/chromium".
  It is a Chromium the Playwright that plang uses can drive; an old one may fail on start.
- `arguments:` are Chromium command line switches. A switch without a value (`--disable-gpu`) is passed as it is, one with a
  value as `--name=value`. The `.pr` has `argumentOptions: {"--disable-gpu": "", "--ozone-platform": "wayland"}`.
- Like the other start settings, a later step that names no browser uses the one the browser was started with.

## A browser the user works in: downloads and closing

Since 0.1.19.230; the rest of this list since 0.1.19.231.

- `start browser` takes `on download call X` and `on close call X` too.
- A window you can see is filled by the page and follows it when it is resized.
- A switch set to false in `arguments` is left out, also one the browser is given by default, e.g.
  `arguments {"--disable-popup-blocking": false}`.
- `save %!download% to "..."` saves the file too (since 0.1.19.232).
- The browser is started with some Chromium features turned off, HTTPS upgrades among them. A switch the step gives
  wins over the default one, so `arguments {"--disable-features": ""}` turns none of them off.
- As root the browser has no sandbox. To have it, run the app that holds the browser as another user, e.g. with
  `start terminal setpriv ...` (see [Process.md](Process.md)).

```plang
Start
- navigate to "https://example.com", profile: "/.db/browser", on download call Downloaded, on close call Closed

Downloaded
- save download %!download% to "downloads/%!download.SuggestedFilename%", write to %file%

Closed
- write out "the browser was closed"
```

- **Downloads.** `on download call X` runs for every file any tab of the browser downloads; X has `%!download%`.
  Save it with `save download %!download% to ...`: the browser deletes a download that is not saved when it closes.
- **Closing.** With `on close call X` the app keeps running while the browser is open, the browser is never closed for
  being idle, and X runs when the user (or `close browser`) has closed it. Without `on close` the app ends when its
  goals have run, and the browser with it.

## The browser's sandbox

The browser runs in Chromium's sandbox, which keeps a hostile web page away from the machine (since 0.1.19.184). It is off
only when plang runs as root on Linux or macOS, where Chromium cannot run it.

Some machines do not let a normal user's browser run its sandbox, and the browser step then fails with the key
`BrowserSandbox`. That happens where unprivileged user namespaces are blocked: many containers, and Ubuntu 23.10 or later
for the Chromium plang downloads. The better fix is on the machine: allow it (on Ubuntu an AppArmor profile for the
browser), or run the system's Chromium with `use browser`, which the distribution has set up. To start the browser without
the sandbox instead, say so in the step; only do that for pages you trust:

```plang
- navigate to "https://example.com", headless: true, arguments: --no-sandbox
```

## A browser that does not start

A browser step fails with the key `BrowserStartTimeout` when the browser has not started within the step's timeout, at
least 30 seconds (since 0.1.19.185; before that it could wait forever with a blank window). One cause is a machine or
company policy that blocks developer tools (`DeveloperToolsAvailability: 2`): plang drives the browser through them, so
the policy has to allow it.

## On Windows

- **Run plang as the user whose screen shows the browser.** A process started as SYSTEM or as a service runs in session 0, and
  Windows never shows its windows on a logged in user's screen. Start plang with a scheduled task for that user: trigger "At log
  on" of the user, "Run only when user is logged on". Work that must run as SYSTEM is a separate plang app that talks to the
  kiosk app, e.g. over [iroh](./Iroh.md).
- **Chromium is downloaded the first time** a browser step runs and none is found (needs internet once), into
  `PLAYWRIGHT_BROWSERS_PATH`, else `%LOCALAPPDATA%\ms-playwright` of the user running plang. Set `PLAYWRIGHT_BROWSERS_PATH` as a
  machine environment variable (e.g. `C:\ms-playwright`) so every user finds the same download.
- The win-x64 runtime is self-contained: no .NET on the machine. It is in the release folder under `win-x64/`.
- **It needs the Visual C++ 2015-2022 runtime (x64)**, which a fresh Windows does not have: `libsodium.dll` (signing, so every
  signed request) and `iroh_bindgen.dll` use `vcruntime140.dll`. Without it a signed request fails with "Could not initialize
  platform-specific components. NSec may not be supported on this platform." Install Microsoft's
  `https://aka.ms/vs/17/release/vc_redist.x64.exe` once, e.g. `vc_redist.x64.exe /install /quiet /norestart`.
