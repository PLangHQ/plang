# webserver: the architect's log

## 2026-12-29: the talk with Ingi begins

The web server module for runtime2. v0.1's was read whole (`origin/main`, `PLang/Modules/WebserverModule/`): what it does over HTTP is worth keeping, how it's built isn't. Nothing is built and no bot is started; there is no plan file yet.

### Replaced decisions

| Was | Now | What changed |
|---|---|---|
| the architect's suggestion: `add route` steps come before `start webserver` | 3 | Ingi: "no, I wouldn't say that": with several servers, nothing says which one a route belongs to |
| the architect's suggestion: `create webserver`, then the routes, then `start %plang%` | 6 | Its reason was wrong: the server can be handed to the goal `on start` calls |
| the architect's suggestion: `before request` runs for files too | 8 | A page with 30 files would run `LoadUser` 31 times. v0.1's own docs say it: "Do not load the user in `on request begin`. It runs for every file too" (`Documentation/patterns/LoadUser.md` on `main`) |
| the architect's suggestion: a static file never has an event, and a file that isn't for everybody is sent by a route's goal | 9 | The server serves it, ranges and all, once the check has passed |
| the architect's suggestion: files are served from `/public` | 10 | What takes its place is asked |
| the architect's suggestion: a step of its own names the folders (`serve files from /ui, /img`) | 11 | The wording goes, the intent stays |
| the architect's suggestion: files are served with no step, by their type | 12 | It still opens files nobody chose to serve |
| 6, in part: the `on start` goal is handed the server as `%webserver%` | 13 | It isn't handed a variable: the server in play is known, as `%!event%` is the event in play (`event/list/this.cs:41`) and `%!screen%` the screen |
| the architect's suggestions: a server's root is for static files only, a static route can have a root of its own, and a root may lie outside the app's folder | 14 | The root is the request app's folder. A sub app is made in its maker's folder or under it (`OutsideItsMaker`), so a root lies there too |

### Decisions

| # | What | Ingi's words | Whose |
|---|---|---|---|
| 1 | Where each actor's data is stored is the database's, not this branch's. The server runs without it | "Let's not worry about that. That's database problem, not your problem. And server can run with it without it fine." | Ingi |
| 2 | Starting a server is a step about as sketched: `start webserver, port 443, certificate "cert.pem"`. The wording isn't final | "Starting a web server, yeah, that's something like that, like you saw." | Ingi |
| 3 | A server is bound to a host and written to a variable, and a route is added to that server. Several servers can run in one app | "we would bind each web server to a specific host. Then we would write that web server instance into a variable, and we could modify that variable in some way" | Ingi |
| 4 | Routes are added and changed on a running server | "We need to have routes added dynamically … we need to be able to modify it now live in the live web servers" | Ingi |
| 5 | A server never answers before its routes are there: nobody gets a 404 for a page that is about to exist | "there will be a split second when the route doesn't exist … That's not good" | Ingi |
| 6 | `on start` is the one option on the start step: `start webserver, …, on start call ConfigureWebserver, write to %plang%`. Its goal is handed the server as `%webserver%` (as `http.request` hands its goal `%chunk%`, `[GoalCallback]`), and runs before the port opens; if it fails, the server doesn't start. Every other moment is an event, bound in that goal or later while the server runs. This is how 5 is met | "Why doesn't the plan[g] go into that action?"; then "Yes" | Ingi |
| 7 | In the docs and examples that goal isn't called `AddRoutes`, since it does much more. The architect's name for it: `ConfigureWebserver` | "let's not call that goal AddRoute as it does much more" | Ingi; the name the architect's |
| 8 | Static and dynamic requests are separate: loading the user for a page must not also load it for each file on the page | "Don't we need to separate static vs dynamic requests … each static file would load user from db" | Ingi |
| 9 | A static file can have an event: a check runs before a file that is sold is served | "I would like to have events load for some static file, eg. I sell access to MP4 file would need to check access to it before serving it" | Ingi |
| 10 | No `/public` folder | "I am not fan of the /public path" | Ingi |
| 11 | The step `serve files from …` isn't written like that; what it's for is right (12) | "I am not a big fan of that step"; "the intent of serve files step is very valid" | Ingi |
| 12 | A file is served only when the app says so. v0.1 serves every file of a type it knows, and that is bad | "currently all static Mike [mime] type files supported are more [or] less served which is bad" | Ingi |
| 13 | In a goal the server calls, no step names the server: `add route "/", call /home/Home` and `before request, call LoadUser` mean the server that called it. A step outside one names it (`to %plang%`) | "I feel like webserver variable is not needed, it's a goal that is called from a webserver" | Ingi |
| 14 | A server's root is the root of the app each request gets: `/` in it is that folder, for goals, files and static routes alike. Nothing is shared with the app that started the server or with another server; a path out of the folder needs permission, as from any app | "the root path of the app for each request gets a app.filesystem with that as the root … it could only see what is under the plang.is folder, nothing would be shared (although possible with permission going out of folder, but usually not done)" | Ingi |
| 15 | A server's root is an app of its own: its own `.data`, so its own key, settings and stores. It follows that two servers with one root are one app and share its data, and a server with no root is the starting app's | "Yeah, app is better" | Ingi |
| 16 | The `on start` goal is the site's own, named as seen from the root: `root /plang.is, on start call Configure` is `plang.is/Configure.goal` | "I don't think you would need /plang.is/, that is already the working dir" | Ingi |

### Leaning, not settled

- **One event for serving requests**, in place of v0.1's nine `on …` options (Ingi: "we would probably have one event there for serving requests"). How 8 and 9 are met (the architect's suggestion): `before request` with no path is the dynamic request's, one a route's goal answers. A static file runs nothing and makes no app (a request app costs about 2 ms and 244 KB, `Tools/Bench/record.md`), unless the event names its path: `before request to /video/* on %webserver%, call CheckAccess`. The first wording, `before each file in /video/*`, got a "Maybe" from Ingi.
- **A static file has a route too:** `add static route "/img/*" to %webserver%`. The server answers only what has a route, a goal's or a static one; anything else is 404. A static route is added, changed and removed while the server runs, as any route (4). Goals and dot folders are never served, also inside one. Asked 2026-12-29.
- **`robots.txt`, `sitemap.xml` and `/.well-known/*` need a route like any other** (Ingi asked how they're allowed; the architect's suggestion): `add static route "/robots.txt", "/.well-known/*"`, one step for several, a file or a folder; `add route "/sitemap.xml", call …` when it's made from data. Nothing is open by itself (12). `.well-known` is the one dot folder a static route may name. A static route can give a content type (some of `.well-known` has no file ending; v0.1 answers those 404). Asked 2026-12-29.
- **A server has a root folder** (Ingi: "What if we want to point to different root dirs"): `start webserver, host admin.plang.is, root /admin`, so its `/robots.txt` is `/admin/robots.txt`. The app's folder when left out. Settled as 14. How it's met (the architect's): the server makes one app in its root when it starts, and each request's app is made from that one, on the same folder. A request app made straight from the starting app would read its goals' `.pr` again at every request, since a maker's goals are shared only on the same folder (`actor/this.cs`, `Goal`). The server's app has its own `.data`, so its own key and settings (identity 25).
- **App or folder, why 15 chose the app.** `/` is the root either way (14); the difference is whose `.data` a request uses: the root's own (an app), or the starting app's (a folder):
  - An app's key, settings and stores are always those of its own folder (identity 25, `actor/setting/this.cs`), so the app way is built. A folder way needs an app that lives in one folder and keeps its stores in another.
  - With the starting app's key a site could sign its own permission into the starting app's folder, since a permission counts when the app the place is in has signed it (`filesystem-permission.md`). 14's wall wouldn't hold.
  - What an app costs: each site needs its own settings (an LLM key, its data sources), and no permission opens another app's `.data`. Two servers that need the same data have the same root; one with no root shares with the starting app. So the root decides what is shared.
- **An app for each website, no root on the start step** (Ingi, 2026-12-30, thinking aloud: "Maybe we are just complicating things … something like IIS had in the old days, where you had like one root and then you had many websites running under that … read from the database what websites are, registered with us … it would simply be an app for each domain that we have, and the root start would just load that app"; "we could even send the certificate to the app if that's needed, so the certificate doesn't live in the app folder"). If it's settled it replaces the root option in 14 and all of 16; 15 stays, and `/` is still the website's own folder. Open: who holds port 443, since only one can.
  - A. Each website's `Start` starts its own server. The website runs alone unchanged. plang has to share one port between apps behind the scenes; the website has its certificate's key whichever way it is handed over (a permission to read the file is the whole app's, a variable is its goals'); and it names its own host, so it could name a neighbour's.
  - B, the architect's suggestion: the starting app's server holds the port and the certificates, and each website is added to it with its host, as in IIS: `add website plang.is, app /plang.is, certificate "/cert/plang.pem", to %webserver%`. The website's `Start` adds its routes, 13 as it is, and its host answers once `Start` is done (5). Added and removed live (4). To run one alone: `start webserver, port 8080, on start call Start`.
- **How 16 is met** (the architect's): the server asks the site's app for the goal with no caller, and such a name is read from the app's root (`goal/list/this.cs`, `Find`), as `run app '/myapp', goal=Process` is. Nothing changes in how a call finds its goal. For the plan: the build warns `GoalNotFound` for a call it can't find from the starting app (`build/unreached.cs`), so it has to know that a server's `on start` goal is the site's; and a site built from the starting app's folder has its `call /home/Home` looked up from the wrong root.
- **The certificate is read from the starting app** (the architect's suggestion): `certificate "/cert/plang.pem"` is the starting app's file, as a path in any step is. An app may read all of its own folder, so a key in the site's root could be read by any of the site's goals. Asked 2026-12-29.
- **Wildcards are plang's own** (the path glob): `*` stops at a folder, `**` goes into the folders under it. A check on `/video/*` doesn't cover `/video/2026/film.mp4`; `/video/**` does.
- **13 holds for a page's goal too** (the architect's suggestion): the server that called it is the one the request came to, so an admin page writes `add route "/summer", call /page/Summer`. A page on another server names the one it means by its host: `to webserver plang.is`. With no server calling and none named, the step is refused; it never picks one, as v0.1 does (`default`, else the first). Asked 2026-12-29.

### Parked

Two servers on one port, told apart by host. Forms that ask the user; the open connection to the page; automatic certificates.
