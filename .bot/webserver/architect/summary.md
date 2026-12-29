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

### Leaning, not settled

- **One event for serving requests**, in place of v0.1's nine `on …` options (Ingi: "we would probably have one event there for serving requests"). How 8 and 9 are met (the architect's suggestion): `before request` is the dynamic request's, one a route's goal answers. A static file runs nothing and makes no app (a request app costs about 2 ms and 244 KB, `Tools/Bench/record.md`), unless an event names its path: `before each file in /video/* on %webserver%, call CheckAccess`, as `before each goal in api/*` does for goals (`goal/pattern/this.cs`).
- **The step names the app's own folders that hold files** (`serve files from /ui, /img, /video`), and nothing else is served, so a `.json` beside the goals isn't open. Asked 2026-12-29.
- **A request's goal reaches the server it came to** through the request, since `%plang%` is a variable of the app that started the server and a request is an app of its own. Asked 2026-12-29.

### Parked

**Who is asking for a video.** A `<video>` tag makes its own requests, and v0.1's service worker signs only page navigations (`js/plang/src/sw/plang-sw.ts` on `main`: `request.mode !== "navigate"`), so `%Identity%` is empty in `CheckAccess`. Either the worker signs these too, or the page makes a link that is valid for one person for a while. A player also asks for one video in many pieces, and the check runs for each, so its answer is cached.

Two servers on one port, told apart by host. Forms that ask the user; the open connection to the page; automatic certificates.
