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
| 14, 15, 16: a server's root, an app of its own, and its `on start` goal named from there | 17 | Set aside with the websites (`.bot/architect/backlog.md`, "Many websites under one root"). The architect's `add website` step isn't what Ingi had in mind |
| the architect's suggestion: `%request%` with `.body`, `.query` and `.files`, as in v0.1 | 18 | Ingi had said `%!user.data%` before (app-systems 348 and 354, and the backlog's schema entry) |
| the architect's suggestion: `signed` on a route | 21 | Ingi: clutter, it would be on every route where it matters |
| the architect's suggestion: a path value's type said with `as` (`%id% as number`) | 22 | Longer to write; the builder is taught the parentheses |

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
| 14 | **Set aside by 17.** A server's root is the root of the app each request gets: `/` in it is that folder, for goals, files and static routes alike. Nothing is shared with the app that started the server or with another server; a path out of the folder needs permission, as from any app | "the root path of the app for each request gets a app.filesystem with that as the root … it could only see what is under the plang.is folder, nothing would be shared (although possible with permission going out of folder, but usually not done)" | Ingi |
| 15 | **Set aside by 17.** A server's root is an app of its own: its own `.data`, so its own key, settings and stores. It follows that two servers with one root are one app and share its data, and a server with no root is the starting app's | "Yeah, app is better" | Ingi |
| 16 | **Set aside by 17.** The `on start` goal is the site's own, named as seen from the root: `root /plang.is, on start call Configure` is `plang.is/Configure.goal` | "I don't think you would need /plang.is/, that is already the working dir" | Ingi |
| 17 | Many websites under one root is in the backlog, and a server has no working dir: it serves the app that starts it. The talk goes on with what one web server must be able to do | "Let's take this multiple website thing and let's just put that in the backlog … we're just complicating the web server at this early stage. So let's skip this and let's skip the working directory" | Ingi |
| 18 | What the caller sends is `%!user.data%`, wrapped in Data, and who the caller is, `%!user.identity%`; `%Identity%` is a shortcut to that one. The same as app-systems 348 and 354: the user's incoming data, whatever it came in on (the console's line, an answered ask, a web request) | "we have a variable exclamation user, and this is kind of the user that we have running now … user.identity, and that would be the same as the identity variable we have today … if we want the data that the user submits, it would be exclamation user.data … all information coming in from the website is wrapped in data" | Ingi |
| 19 | The query and the body are separate | "Yes, I agree that query and the body, it's separate" | Ingi |
| 20 | A goal reads what the caller sends in one way, signed or not. A visitor whose page sends signed Data (plang's js, its service worker) and one who opens the same link for the first time, with a plain unsigned GET, get the same `%!user.data%` from the same goal | "He opens the website for the first time. That goal, that's going to take that query string, that search string. We cannot have different implementation of if the user is coming in for the first time or, have been visiting before" | Ingi |
| 21 | What needs a signature is said by path with an event, not on each route: `before request to /order/**, require signature` | "I have problem with this signed property because then we need to start to define that on every route"; then "Yes, I like the event setup before request required signature. It's good." | Ingi |
| 22 | A value in the path has its type in parentheses, as in v0.1: `add route "/product/%id%(number)", call /product/Show` | "I like the 0.1 version of the defining the ID as number. So just have parentheses and number … Just to save a little bit" | Ingi |
| 23 | The most exact route wins: a hard-coded path comes before one with a value in it. The server puts a new route where it belongs, whenever it is added | "Who says that? We can put it wherever we like, and we could put the rule that hard-coded paths come before dynamic paths. And yes, I think like the exact route wins" | Ingi |
| 24 | A POST needs a signature by default; a GET is open | "A post should need a signature by default. Yes." | Ingi |
| 25 | A page's goal writes out only its own part, and the server puts the layout around it when the browser opens the page. On a page that is already open, plang's js gets the part alone. The goal can't tell which; the layout is set once | "Yes, this is correct structure." | Ingi |

### Leaning, not settled

- **One event for serving requests**, in place of v0.1's nine `on …` options (Ingi: "we would probably have one event there for serving requests"). How 8 and 9 are met (the architect's suggestion): `before request` with no path is the dynamic request's, one a route's goal answers. A static file runs nothing and makes no app (a request app costs about 2 ms and 244 KB, `Tools/Bench/record.md`), unless the event names its path: `before request to /video/* on %webserver%, call CheckAccess`. The first wording, `before each file in /video/*`, got a "Maybe" from Ingi.
- **A static file has a route too:** `add static route "/img/*" to %webserver%`. The server answers only what has a route, a goal's or a static one; anything else is 404. A static route is added, changed and removed while the server runs, as any route (4). Goals and dot folders are never served, also inside one. Asked 2026-12-29.
- **`robots.txt`, `sitemap.xml` and `/.well-known/*` need a route like any other** (Ingi asked how they're allowed; the architect's suggestion): `add static route "/robots.txt", "/.well-known/*"`, one step for several, a file or a folder; `add route "/sitemap.xml", call …` when it's made from data. Nothing is open by itself (12). `.well-known` is the one dot folder a static route may name. A static route can give a content type (some of `.well-known` has no file ending; v0.1 answers those 404). Asked 2026-12-29.
- **Wildcards are plang's own** (the path glob): `*` stops at a folder, `**` goes into the folders under it. A check on `/video/*` doesn't cover `/video/2026/film.mp4`; `/video/**` does.
- **13 holds for a page's goal too** (the architect's suggestion): the server that called it is the one the request came to, so an admin page writes `add route "/summer", call /page/Summer`. A page on another server names the one it means by its host: `to webserver plang.is`. With no server calling and none named, the step is refused; it never picks one, as v0.1 does (`default`, else the first). Asked 2026-12-29.

- **How 18 is met** (the architect's suggestions):
  - `%!user%` is a shortcut goal, as `%!event%` is: `return %!app.actor["user"]%`. `data` on the actor is new on the locked core, and it is Ingi's own.
  - It mirrors what `http.request` answers: `.` is what was sent, `!` how it came (`%!user.data!headers%`, `!method`, `!path`, `!ip`), and the body isn't read until it's used. A file in a form is a field of it. A signed request's signature is the Data's own, so `%!user.identity%` is who signed `%!user.data%`.
  - **The query (19):** `/search?q=shoes` has no body, so the query is the data; with a body, the body is the data and the query is `%!user.data!query%`. Mixed, a url could add a field to a body the caller signed or a program checked.
  - `%Identity%` today is the asker's actor's, so in a goal run as System it's the app's own (`code-modules.md`). As a shortcut to `%!user.identity%` it is the caller's there too, and `%MyIdentity%` stays the app's. To confirm.
  - Agreed earlier with Ingi (backlog, the schema entry): `set %form% = %!user.data% as createUser.schema.json`, and an empty input from a form is null. `docs/modules/variable.md` and `schema.md` still say `%request%`: for the docs pass.

- **How 20 is met** (the architect's): the server makes `%!user.data%` before any goal runs; the signature, and so `%!user.identity%`, is the only difference. It asks two things of plang's js: a link's query is sent as the data, its values as text, as a browser writes them (`page=2` is "2", never 2), and the address stays in the address bar so it can be copied. Method and address are the Data's properties, so they are signed with it (v0.1 binds a signature to both). An unsigned page load is not only the first one: v0.1 measured that a hard reload goes around the service worker, and that Chromium loads a returning visitor's page twice, once unsigned (`Documentation/patterns/FirstPageLoad.md` on `main`); search engines and link previews never sign. So opening a link must not change anything.
- **How 21 is met** (the architect's): the event of 9 with one new action of the module's, which a goal can also have as its own step. A route added later under `/order` is covered. Not a plain `throw …, status 401`: a 401 also comes from an API the goal calls, or a missing llm key (`MissingLlmKey`), and those aren't the visitor's.
- **A signature on everything is out** (Ingi, 2026-12-30: "What if we always require signature? We can't do that because search engines don't have that capability. Okay, scrap that idea"). What stayed is 24: reading is open, sending is signed. Search engines, link previews and a first visit only read (GET), and plang's js signs all it sends, so a POST could need a signature with nothing written; it also stops another website from posting a form in the visitor's name, since it can't sign. The exception is a sender that isn't plang, as a webhook, and its route says so: `add route "/webhook/github", POST, no signature, call /webhook/Github`. A private page (a GET) is said by path (21). The word `no signature` is the architect's.
- **A route's line is its path and its goal** (the architect's suggestion): GET and the size have a default (`%!webserver.setting.request.size%`), and a line says only what differs: `add route "/photo", POST, max 20 mb, call /photo/Save`.
- **What an unsigned request gets where a signature is required** (Ingi asked how it was envisioned; the architect's suggestion): a 401, and the goal doesn't run. To a browser opening the page (a GET that accepts html) the 401's body is a small page with plang's js: it makes the key when the browser has none, asks the same address again signed, and shows the answer in its place. Once only: a signed request that is refused too (a clock that is wrong) shows why, so it never loops. Any other caller, and an unsigned POST, gets the 401 as an error. A brand new visitor comes back with an identity nobody knows, so what they see is the goal's to say. The app can have a page of its own in place of plang's. Cost: one more round trip, on a first visit or a hard reload.
- **How 23 is met** (the architect's): a value with a type comes before one without. The same path and method is the same route, and the new one replaces it, as in v0.1.
- **How 22 is met** (the architect's): `/product/abc` doesn't fit `%id%(number)`, so it's a 404 and the goal never runs, as in v0.1. For the plan: `%id%` in that step names a variable to be made at each request, so the step mustn't read it when it runs. Upper and lower case are the same and a slash at the end is optional, as in v0.1.

- **How 25 is met** (the architect's; as v0.1's `render "x.html", navigate` with a default layout, `Documentation/patterns/PageLayout.md` on `main`): the layout is set once, in the goal `on start` calls (`set layout "/ui/layout.html"`), and a page's goal writes out only its own part. Opened in the browser, signed or not, the answer is the whole page: the layout with the part in it. Clicked on a page that is open, plang's js asks, gets the part alone and puts it in its place. What decides is who asks, the browser or plang's js, never the signature. The goal doesn't know which (as 20). Runtime2's `ui.render` has no layout and no target today, so this is new.
- **Part of a page or the page, and the address, without `navigate`** (Ingi, 2026-12-30: "sometimes you want to render part of a website without changing the URL, and sometimes you want to render the page and change the URL. So how would you solve that without navigate?"; the architect's suggestion). The address changes only when the answer is a page that opens at that address for somebody else too (20):
  - A page (a GET, no element named): `write out %page%`. It goes in the layout's main part, and the address becomes the route's.
  - A part: `write out %count% to #cartCount`. Only that element changes and the address stays. `#name` in a step is already an element of a page (`os/system/modules/ui/element.notes.md`).
  - A POST never changes the address, since nobody can open it; one that ends on another page says so: `redirect to "/order/%id%"`.
  - v0.1's docs already pair them so: page routes are GET with `navigate`, the parts are POST with `target` (`Documentation/patterns/PartialUpdate.md` on `main`). A filter that should be in the address is the page's own GET (`/search?q=shoes&color=red`), which sends the main part whole. Not covered: v0.1's `replace state` (another address with nothing loaded). Asked 2026-12-30.
- **What is written out decides what the caller gets, nothing on the route** (the architect's suggestion; in v0.1 the route says `content type application/json`): a rendered `.html` is already html in runtime2 and not a text (`docs/modules/ui.md`, "HTML Encoding"), so the value says what it is. Html is a page (25), a list or a dict is json, a file or an image goes as itself, and a text is a text, escaped when it's put in the layout, so what a user typed never runs as html. Plang's js gets Data whichever it is. Asked 2026-12-30. After it: status, headers, a cookie, a redirect, a file to download.

### To go through, one at a time (listed for Ingi 2026-12-30)

1. The request: `%!user.data%` (18, 19, 20).
2. Routes: done (22, 23, 24).
3. The answer: a page or json, status, headers, a cookie, a redirect, a file.
4. Errors: what the caller sees on a 404 and a 500, pages of the app's own; no goal names in an answer.
5. The caller: a signed request, a browser's login.
6. The certificate: files, renewal, port 80 to 443, www. How the certificate's key is kept from the app's goals.
7. Limits: size, time, how many at once and how long they wait, per caller.
8. Other sites and proxies: which sites may call, which proxy is believed about the caller's address, a browser's safety headers.
9. Static files: cache, compression, a big file in parts.
10. Running: stop, a new version without losing requests, a log of requests and its numbers.
11. The open connection to the page, and forms that ask the user (parked).

### Parked

Two servers on one port, told apart by host: with the websites in the backlog (17). Forms that ask the user; the open connection to the page; automatic certificates.
