# webserver: the architect's log

## 2026-12-29: the talk with Ingi begins

The web server module for runtime2. v0.1's was read whole (`origin/main`, `PLang/Modules/WebserverModule/`): what it does over HTTP is worth keeping, how it's built isn't. Nothing is built and no bot is started; there is no plan file yet.

### Replaced decisions

| Was | Now | What changed |
|---|---|---|
| "How 41 is met": the time runs until the answer was sent, a file's too, and every request to a route is counted | 150 | A file's time runs until it starts to go out, and what is refused before anything runs isn't counted: both would say more about strangers than about the app |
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
| the architect's suggestion: `navigate` goes, and a POST that ends on another page says `redirect to` | 26 | The two are different things: `navigate` changes the address by the browser's history, `redirect` is a 302. `navigate` is left out only where the client's own address is right |
| the architect's suggestion: a step `show error details`, as in v0.1 | 30 | It is about who is looking, so it holds for all that asks and not only for errors |
| the architect's suggestion: the row from the table goes under the user, `%!user.profile%` | 32 | Ingi: "I don't like the profile solution because the table is users, so the user should be those data or those columns" |
| the architect's suggestion: one `%user%`, the app's columns by a dot and plang's facts by `!` (`%user!identity%`) | 32 | It mixes two people when an admin loads somebody else's row, and it reserves a name in every program, so a `%user%` nobody set is no longer told |
| the architect's suggestion: a step `restart webserver` takes a new version of the goals | 39 | Goal files reload by themselves, so no step is needed for it |
| the architect's suggestion: v0.1's count of requests and times is left out, an app counts from its own table | 41 | A table costs an insert for each request, and a percentile there has to sort them all |
| the architect's suggestions: a step `get request metrics`, then `%!webserver.time.hour%` | 42 | They are read by their path, and `count` and `error` aren't times: `time` alone reads like a clock |
| the architect's leaning: headers, method, path and cookies as `!` facts of the data (`%!user.data!headers%`) | 43 | The user didn't submit them, the browser sends them along |
| the architect's suggestion: the open connection is its own plan, after this one | 48 | Ingi designed it here |
| the architect's suggestion: `ask` on the web waits for encryption, since the whole snapshot would be readable in the page | 52 | No snapshot goes to the page: only the place and what the developer names |
| the architect's suggestion: `keep` on the web comes with the encryption branch | 53 | The plan takes it as working |
| the architect's suggestions: v0.1's plang.js is brought over and changed; plang 2 checks P-256 on this branch | 66, 67 | It doesn't follow OBP; other algorithms come with it |
| the architect's, in the plan and in `js.md`: a signed request's method and address stand in the Data's `properties` | 76 | Properties go along when a value is passed on, so a server could sign a stranger's request |
| stage 1's fix as the coder built it: the disk asked at every call of a held goal | 78 | It cost every plang app 19 µs and 7 KB a call |
| stage 1's `route.address`: an address can never come from a variable | 77 | Three answers for one question (codeanalyzer), and routes from a table wouldn't work |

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
| 26 | The address is the client's own: it knows what it asked for, and shows it when the answer is a page; a part, `write out %count% to #cartCount`, leaves it. `navigate to "/order/%id%"` puts another address in its place, through the browser's history, and loads nothing. `redirect` is another thing, the 302 status, and is seldom used | "unless we want to override that URL, we just do it like this. So if we want to change that URL in the client, we would actually send navigate. Redirect is not, it's different than navigate. Navigate uses the history object in the browser to change the URL. Redirect sends the 302 status" | Ingi |
| 27 | What plang's js asks for is answered in plang's own format, as a Data it knows how to work with, whatever the goal wrote out | "if the request is signed, the content type is always going to be application/plan[g] plus JSON, because then the JS library is going to receive that as data object, and it will know how to work with that data object" | Ingi |
| 28 | A file goes as itself, with its own content type, to plang's js too | "let's keep it like you suggested there in the table. It looks good. So file can go as its own content type, also when Plan[g].js asks for it, yes" | Ingi |
| 29 | What is thrown in a step is a message for the user, and they see it. Any other error (a 500 is usually the runtime's) shows them little; a developer sees everything, as in v0.1. The error pages that ship look nice | "Let's make the error pages, the default error pages, look nice. No, not very raw and ugly like most web servers do … when we throw in blank step, that is an error message for the user. He should see 500 are usually runtime errors, and we shouldn't show much there for the user unless it's the developer. Then we want to see everything, just like 0.1 does today" | Ingi |
| 30 | Being a developer is a fundamental thing, not a column in a database and not only about errors: a step such as `set user as developer`, run in whatever goal the app chooses (for a sysadmin, say), makes this request a developer's, and what renders asks it | "I think we will have something on the app where we can enable developer mode … In that goal, we have set user as developer. That would then set the context of this request as a developer … So we would not have this as a column from a database like you're drawing there. This would be more fundamental thing on the app level or the context level" | Ingi |
| 31 | It is `%!user.developer%` | "Yes, I actually like this. User.developer." | Ingi |
| 32 | `%!user%` and `%user%` are two names, since they are two things: who is here, which is plang's, and a row the app loaded, which can be anybody's. No variable name is reserved | "Yes, let's do it like this. You're right, this is a separate thing. It should be separate names." | Ingi |
| 33 | The certificate is a file named on the start step, and the server reads it again when it changes, with no restart. Getting one from Let's Encrypt by itself is in the backlog | "Yes." | Ingi |
| 34 | With a certificate, the server also answers port 80 and `www.`, and sends both to the one https address, with nothing written | "Yes." | Ingi |
| 35 | The limits are settings with a default: a request's size 16 kb, its goal's time 30 s, how many at once (the load test says), and 2 s to wait for a turn. A route can have its own size and time | "I agree with those numbers. The only thing I would say is the request size. 16 kilobytes is actually deliberate. I want to be able to cut off the request as soon as possible, and in 99% chances it's below 16 kilobytes" | Ingi |
| 36 | Two lists of who the server trusts, both empty until the app says otherwise: `%!webserver.setting.proxy%` and `%!webserver.setting.origin%` | "Yes, I like these settings. They are quite good." | Ingi |
| 37 | The caller's address is on the user, `%!user.ip%`, not on the data they sent, and is an object: `.ip4`, `.ip6` and `.proxy` | "%!user.data!ip% should %!user!ip% I think, maybe the ip should be object, so we can have ip4, ip6 property, forwarder, etc."; then "yes" to the dot and the names | Ingi |
| 38 | The browser asks each time whether a static file changed, unless its route says `cache 30 days`; one file can have its own, by a route of its own | "Yes, let's do that. Would it be possible to also cache individual files?" | Ingi |
| 39 | Any goal file reloads by itself while the server runs; a restart is only for when the runtime changes. A new process taking over the port without a gap is in the backlog | "Yeah, we only need to restart the web server if the runtime changes. Any goal file should hot reload. Yes, let's keep the first version like that." | Ingi |
| 40 | The server writes only problems by itself, to the `error` channel; saving each request is an event the app adds, `after request, call SaveRequest` | "Yes, I think that's the correct way to do it." | Ingi |
| 41 | The server counts its requests' times itself, in C#: `count`, `error`, `p50`, `p90`, `p95`, `p99` and `max`, for the server and for each route, static files apart | "we should plan for having like P50, P90, P95 and so on. Because I think that needs to be in the C# code, so it doesn't cost us much"; "Yes, I think those are the right numbers." | Ingi |
| 42 | The numbers are on the web server instance, not on the app, under `metric` | "You're correct. Of course, it should live on the web server instance, not on the app. would you then add a property to web server instance that's called metric? I find it kind of strange, this web server .time." | Ingi |
| 43 | `%!user.data%` is only what the user submits. What the browser sends along is on the user itself: `%!user.cookie.theme%`, `%!user.header…%` | "Wouldn't it just be !user.cookie? … Isn't data only what the user submits? The cookie and header and all of that, that's not what he's really submitting by himself. That's more browser related." | Ingi |
| 44 | The answer's status and headers are steps: `set response status 201`, `set response header "X-Robots-Tag" to "noindex"`, and a cookie the same way | "I think those set statements are correct. Set response status and set response header." | Ingi (he named two; the cookie's step was in the same sketch) |
| 45 | The page they asked for is `%!user.path%`, an object: alone it is the path, and more is behind a dot, the query string and so on | "Yes, that path is correct. I'm wondering if that path is an object with more detail in it. And if we just do dot path, we just get path. But then if we do maybe dot path dot query string and so on."; then to `query` and `url` in it: "Yes, that structure looks good." | Ingi |
| 46 | A browser's safety headers are on by default: no other website shows a page inside its own, the browser never guesses a file's type, and https at once for 30 days. A page changes them with `set response header` | "Looks good" | Ingi |
| 47 | Each `write out` goes straight to the browser as it happens | "yes, we should stream straight to the browser. So we flush each time the write out happens." | Ingi |
| 48 | The open connection is in this version. A step writes to one identity, to everyone connected, or to everyone on a page; a page is subscribed to by a step in its goal | "find that identity in the dictionary and write the message out just like we do with write out … We would also need to have the ability to push to all connected users … I would like to then have a step there that says subscribe to page … everybody on this specific page send them the new price." | Ingi; to the steps: "I think this is pretty close to being correct" |
| 49 | The open connection is v0.1's: one request the server keeps writing to, no WebSocket | "I'm okay to use the long poll. Let's keep that." | Ingi |
| 50 | Subscribing to a page: the server signs it in its answer, the client sends that back to subscribe, and the client unsubscribes when the user leaves the page | "we need to get signed message from the server that then the client sends back to the server and says, I want to subscribe to this. We also need to have the client unsubscribe from it, because when he leaves the page, we don't want to send him information." | Ingi |
| 51 | `subscribe to page` takes the page's path as its key, or a key of one's own | "Yes, the page path is the right key, and with the option of sending my own key. So subscribe to page is perfect." | Ingi |
| 52 | `ask` on the web gives the browser a callback, never a snapshot: which goal and which step, signed whole, and only what the developer sends along, encrypted. No other variable lives on; an `on callback` goal loads what the next steps need | "it's not really a snapshot on a stateless instance, so web is stateless … That callback structure defines exactly which goal, which line or step that execution is in. If … the developer wants to maintain some data, he needs to send that with the callback. We are not storing all the variables between callbacks … the ask user would have some on callback event that would kind of load all the variables the developer needs for the next steps" | Ingi |
| 53 | The plan takes encryption as working: `ask` and what it keeps are both in this version. The encryption branch makes it so | "There's another branch working on encryption, so let's just assume it works … even though you're not encrypting it, let's just assume it's encrypted." | Ingi |
| 54 | The callback holds the call stack, so the goals that called go on after the one that asked | "when the goal that asked the question finished, it didn't go back up to the parent goal. That was a problem. So if we can somehow include the [call] stack, so we can actually continue the execution properly … usually call stack is about 3 levels or something" | Ingi |
| 55 | The callback is kept small | "we also want to be careful with the amount of data the callback is. And now, in the old times in ASP.NET, we had view state. That was huge … if we can reduce the size of that callback, that would be really nice." | Ingi |
| 56 | `on callback` and `keep` are also on the step that calls: each goal says what it needs back | "Yes and yes" | Ingi |
| 57 | A callback has a limit, 2 kb, a setting; a bigger one stops the `ask` and names what is big | "Yes and yes" | Ingi |
| 58 | A static file has a route, `add static route "/img/**"`; `*` stops at the folder, `**` takes the folders under it | "Yes to all" | Ingi (the architect's suggestion, listed for him 2026-12-30) |
| 59 | `robots.txt`, `sitemap.xml` and `.well-known` each need a route; nothing is open by itself | "Yes to all" | Ingi (the architect's suggestion, listed for him 2026-12-30) |
| 60 | `add route` in a page's goal goes to the server the request came to | "Yes to all" | Ingi (the architect's suggestion, listed for him 2026-12-30) |
| 61 | A route whose sender can't sign says `no signature`: `add route "/webhook/github", POST, no signature, call /webhook/Github` | "Yes to all" | Ingi (the architect's suggestion, listed for him 2026-12-30) |
| 62 | An unsigned browser that opens a page needing a signature gets a small page with plang.js, which signs and asks again, once; anybody else gets a 401 | "Yes to all" | Ingi (the architect's suggestion, listed for him 2026-12-30) |
| 63 | The layout is set once, `set layout "/ui/layout.html"`, in the goal `on start` calls | "Yes to all" | Ingi (the architect's suggestion, listed for him 2026-12-30) |
| 64 | `%Identity%` is always the caller, in a goal that runs as System too; `%MyIdentity%` stays the app's | "Yes to all" | Ingi (the architect's suggestion, listed for him 2026-12-30) |
| 65 | What a visitor sends is kept as they wrote it, and is made safe when it goes into a page. `clean`, for html a user wrote, is in the backlog | "Yes, just add it to backlog, it's not really webserver concern" | Ingi |
| 66 | plang.js is a branch of its own: a full rework, as OBP | "The plang js framework will need full rework , it doesn't follow Obp, so it's a special branch" | Ingi |
| 67 | This branch takes Ed25519 as the browser's key. Other signing algorithms come with plang.js | "Plang needs to learn other signing algos, but this comes with Plang js do let's assume ed25519" | Ingi |
| 68 | The six additions to the locked core, as the plan lists them: `%!user%`; a user's identity is who signed; `%Identity%` is the caller in a system goal too; `developer` on the actor; an app made from a request, inside the code only; a setting a sub app hasn't got is its maker's | "Agree" (to "Is it yes to these six?") | Ingi |
| 69 | The line starts, stage 1 first, with a review after each stage, security's too | "yes you can start" | Ingi |
| 70 | Ingi prepares plang.js beside this branch. What the server's plan knows about it is in `plan/js.md` | "I will start to prepare the js framework, can you send orchestrator info that you are aware of" | Ingi |
| 71 | A signature covers the bytes as they were sent, for C# and the browser alike; a signed Data keeps its bytes. A small branch of its own, after `encryption`; stage 3 stands on it. Where the name of a saved value goes then is still to be asked | relayed by `ph-architect-plang-js` (plang-js 15): "Ok, transporting is majority of the signatures do it's fine … it is ok to keep double I guess, and it is not something you need to think about" | Ingi |
| 72 | The browser's key is Ed25519, with P-384 where the browser has none. v0.1's P-256 keys are left behind. All on plang.js's branch; 67 stands for this one | relayed (plang-js 17, 18): "Sorry, should have said a), Ed with p-386 as fallback"; "Yes left behind" | Ingi |
| 73 | The server serves plang.js itself and puts its line before `</head>` in full pages; a setting turns it off. Built on plang.js's branch | relayed (plang-js 19, 20): "Yes"; "Ok" | Ingi |
| 74 | `subscribe to website`: as `subscribe to page`, but leaving a page doesn't end it. A step, no setting. Built with the open connection | relayed (plang-js 21): "maybe it's rather \"- subscribe to website\", that would always keep open connection"; "Step is enough" | Ingi |
| 75 | A moment `before page load`: the browser asks for a whole page. The module's own event, so nothing new in the core. Stage 5. The architect's: it runs after `before request`, not for a file, and not when plang.js follows a link, so it is no place for an access check | relayed (plang-js 22): "Yes" | Ingi |
| 76 | A signed request says its method and address in a contract of the signature, not in the Data's `properties` | | the architect; security ran the attack (F1) |
| 77 | An address that is one variable whole is what the variable holds; a `%name%` in an address that begins with `/` is the request's | follows from 4: "We need to have routes added dynamically" | the architect |
| 78 | A goal that is held asks the disk at most once a second whether it changed | Stage 1's fix asked at every call: 19 µs and 7 KB, in every plang app | the architect |
| 79 | A goal whose `.goal` is there and whose `.pr` is gone is refused as not built; the next goal of its name never runs in its place | | the architect (security, F6) |
| 80 | A value in the path has a plain name of its own, never plang's; the values are set before the `before request` events | | the architect (security, F2) |
| 81 | Nobody signed: `%!user.identity%` and `%Identity%` are empty, in a system goal too | | the architect (security, F3) |
| 82 | The caller is who signed the outermost layer. A signed body and an `X-Signature` together are a 400 | | the architect (security, F4) |
| 83 | For a body that isn't plang's, the signature covers its hash and its content type | | the architect (security, C) |
| 84 | A POST with no `no signature` on its route is refused from stage 2, before there are signatures | | the architect (security, F7) |
| 85 | `before request to /admin/**` holds for `/admin` too, whatever the case | | the architect (security, F6) |
| 86 | The time holds the whole request: its body, the check, the goal and what it started in parallel. The size is counted unpacked too | | the architect (security, F8) |
| 87 | A visitor's body may name only plain types: text, number, bool, datetime, list, dict, binary. To be said to Ingi before stage 3, since `from-outside` is open with them | | the architect (security, F5) |
| 88 | A cookie is `HttpOnly`, `SameSite=Lax`, and `Secure` over https, unless the step says otherwise | | the architect (security, F11) |
| 89 | Which signatures were used is in memory: a new process forgets it, a reload doesn't. The docs say it. No setting turns the check of a request off | | the architect (security, C) |
| 90 | `response.cookie` is an action of its own, since only a cookie has `expires` | | the architect (the coder and the codeanalyzer said it) |
| 91 | The server is one of the starting actor's tasks; a request's app lives by the server. SIGTERM is taken as Ctrl+C, in stage 2 | | the architect (the coder's run, doubt 6) |
| 92 | `when a request comes to /video/**, call CheckAccess` is an event, as the builder taught it; `when someone asks for /about, run …` is a route | | the architect |
| 93 | `port 0` takes a free port, and `%plang.port%` says which | | the architect (the test designer's assumption) |
| 94 | `after request` reads `%!event!item.path%`, `.status`, `.duration`; the visitor's number is the error's `id` | | the architect (the test designer's assumptions; both are how it is read today) |
| 95 | `stop` waits for what runs after an answer too, within `stop.wait` | | the architect |
| 96 | Stage 2 is built in two runs, each reviewed: the server, its addresses and a request's app; then what comes in and goes out | | the architect |
| 97 | What run 1 cost a root app: 10 KB at birth (2,040 to 2,050) and 29 KB in the bench's root request (3,126 to 3,155), on planghost. Four new item types a root reads once, about 5 KB each (`webserver.path` and the server's three settings classes), are most of it, and they stay: they are what a goal reads and sets. About 6 KB has no single cause found. A sub app's birth is as it was (35 KB), and a sub app's request is lighter (194 to 180) | | the architect (measured by the coder and the codeanalyzer) |
| 98 | `on start call X in parallel` is refused: the step promises that the goal is done before the port opens | | the architect (the codeanalyzer's finding) |
| 99 | A page that starts a server is held to its request's time, and the server ends with it. Nothing is built for it | | the architect |
| 100 | A visitor who leaves doesn't stop the goal; its time does | | the architect (security, F8) |
| 101 | The number of connections gets a limit, a setting of the server's, in stage 6, before anything is on the internet | | the architect (security, F14) |
| 102 | An error nobody threw is a 500, whatever its own status is; one a step threw keeps its own. An error a step only throws on (`throw %!error%`) is a 500 | | the architect (the coder's) |
| 103 | A redirect ends the request's goal: no step after it runs, not in the goal that called it either, and in a `before request` the page's goal never starts. The answer is the 302 alone. `after request` runs as after any other | | the architect, told to Ingi 2026-12-31 (v0.1 does the same: its `Redirect` ends every goal up to the top one) |
| 104 | A received page contains the text in it: `code` answers `contains` itself, as `text` does | | the architect (the builder's question) |
| 105 | `%error.id%` can be read in plang: it is the number the visitor was given (94), so the one who gets the error has to be able to save it and look it up | | the architect (the builder's question), told to Ingi 2026-12-31. `error` isn't on the locked list |
| 106 | What run 2 costs a root app stays: 45 KB more at birth (2050 → 2095 KB) and 52 KB more for a root's request (3155 → 3207 KB). It is three new item types (`webserver.ip`, `webserver.request`, `webserver.request.pattern`) and the action `response.cookie`, each read once at a root's birth. A sub app's birth and request are as they were. The other 30 KB, defaults for every nested setting, is out again | | the architect (measured by the coder and the codeanalyzer) |
| 107 | The pattern of an event takes the words a route's address takes: `before request to /product/%id%` covers every `/product/…`. What neither can hold is refused, so no pattern stands there covering nothing | | the architect (security, F16) |
| 108 | A template's values are escaped in every format a browser reads as markup: html, and all of xml. A `.js` template is settled with the pages (stage 5) | | the architect (security, F17) |
| 109 | What a template rendered is text, whatever its format is. It is never read as a file's name | | the architect (security, F18) |
| 110 | Stage 4, files, goes before stage 3, which waits for the signature branch | | the architect (the plan says it) |
| 111 | One route answers a file's address, the most exact one. When it has no such file it's a 404, and no other route is asked. A folder is a 404 too | | the architect |
| 112 | Never sent, whatever the route says: a goal, a `.pr`, and anything with a name that begins with a dot, a file or a folder (`.env` too). What counts is the file that would be sent, so a link to a goal isn't sent either. `/.well-known/` with its own route is the one exception (59) | | the architect |
| 113 | A file is sent from the disk as it streams, never held whole. The request's time holds the events before it, not the sending: a film takes as long as it takes. A file a goal writes out goes the same way, in parts too, but inside the route's time, since the goal is still running | | the architect (28, 35) |
| 114 | Only files are packed (text kinds, for a browser that takes it). A page of a goal isn't: a page that holds a secret and something the visitor chose can give the secret away by its packed size. Looked at again in stage 6 | | the architect |
| 115 | `before request` with no address runs nothing for a file. One that names an address runs, and `/**` names one, so `before request to /**` runs for every file too, and all that is bound to the request runs with it | | the architect (8, 9; the coder's reading) |
| 116 | How long a browser keeps a file is written in days or less: `cache 365 days`. `cache 1 year` doesn't build, since a duration knows no year | | the architect (the builder's question); the year is in the backlog |
| 117 | Stage 6 goes before 5 and 3: 3 waits for the signature branch, 5 for Ingi (the error pages, the database a page reads), and 6 for nobody | | the architect |
| 118 | The certificate is read by the step that starts the server. What can't be used (not there, not allowed, doesn't read, a key that doesn't fit) is the step's error. What only a browser minds (run out, another name) is told on the `error` channel, and the server starts, since what renews a certificate may need it running | | the architect (33) |
| 119 | Whether the certificate's file has changed is asked when somebody connects, at most once a second, as a goal's is (78). The new one is taken when it and the key fit; until then the old one holds, and the `error` channel says why, once for each change. Nobody is asked for a permission then: a certbot link leads to another file at each renewal, so the permission must cover its folder, and the error names the place | | the architect (33) |
| 120 | The plain port is a setting, `http.port`: 80 when the server's own is 443, none on another port. `0` is a free one, and `%plang.http.port%` says which. One that can't be opened doesn't stop the server; the `error` channel says it | | the architect (34) |
| 121 | What is sent on to the one address goes with 308, so a POST stays a POST, with the path and query as they came. Its body isn't read, and no route, event or app is asked. `www.` put before the host or taken off it is sent on the same way | | the architect (34) |
| 122 | A request for another name than the server's is a 421. A server with no host takes `localhost` and this machine's own numbers only: a page anywhere can point its own name at 127.0.0.1 and read what answers there. `host 0.0.0.0` has no name, so it takes any, and so does a request from a named proxy | | the architect |
| 123 | From a proxy in `proxy`, `X-Forwarded-For` says who asked: the last address in it that isn't itself a named proxy. `X-Forwarded-Proto: https` makes the request an https one, for cookies and for the safety headers. `%!user.ip.proxy%` is who connected | | the architect (36, 37) |
| 124 | A page of a website that isn't in `origin` can't post, put or delete here: 403, and the `error` channel names the website. It can ask with a GET and can't read the answer, as everywhere on the web. One that is named may do both, with its cookies. `*` is refused: a page anybody may read says so itself, with `set response header` | | the architect (36) |
| 125 | The safety headers are `X-Content-Type-Options: nosniff` and `X-Frame-Options: SAMEORIGIN`, and over https `Strict-Transport-Security: max-age=2592000`. They go with every answer, a file's and an error's too | | the architect (46) |
| 126 | `connection.concurrent` is 10,000 from the start, and is read as the port opens. The load test says whether it's right | | the architect (101) |
| 127 | No static route sends a key: a file whose name ends with `.pem`, `.key`, `.pfx` or `.p12`, in any case, and the server's own key whatever it is called. certbot keeps the old keys beside the new one, so the one in use isn't enough. A goal can still `write out file` one | | the architect (112; the test designer found the old keys) |
| 128 | http/1.1 only, for now: http/2 is in the backlog (142). A goal's page still goes unpacked (114) | | the architect |
| 129 | "Its own website" in 124 is the name and port the visitor asked for (`Host`, once 122 has judged it), and on a server with a certificate only over https. From a named proxy, `https://` and the server's `host` is its own too, since a proxy may put another `Host` in | | the architect (the test designer's question: behind a proxy, each POST from the website's own pages would be a 403) |
| 130 | The port in `Host` isn't judged, since a machine or a container may send another port on to the server's. The plain port judges the name as the other one does: another name is a 421, never sent on | | the architect (the test designer's questions) |
| 131 | `connection.concurrent` counts the connections to both ports together | | the architect (the test designer's question) |
| 132 | A server that answers this machine only never says `Strict-Transport-Security`: the developer's browser would want https from every port of `localhost` for 30 days | | the architect (the coder's question) |
| 133 | A connection that says nothing is closed after 30 s, on both ports, before its first request and between two. The plain port closes the connection when it has answered | | the architect (security, F22). One machine can still open many: a limit for each caller is left out (35) |
| 134 | What is never sent (112, 127) is judged with a backup's ending taken off the name: `.bak`, `.old`, `.orig`, `.save`, `.tmp`, `~`, one or more. `privkey.pem.bak` is a key, and `Start.goal~` a goal | | the architect (security, F24) |
| 135 | No server of an app sends the key of another server of the same app | | the architect (security, F23) |
| 136 | What stage 6 cost a root app: 54 KB at birth, for its new types and settings, once for each process. A sub app's birth and its request are as they were (35 and 180 KB). It stays: plang finds a type by its name. That every module's types are born with every root app is in the backlog, since it's the locked core's | | the architect (measured by the codeanalyzer, v14 and v15) |
| 137 | Stage 7 goes before 3 and 5, but for the shared cache, which waits for Ingi (what an answer is kept under when many visitors share it) | | the architect |
| 138 | The setup goal has run again when a goal that ran in it is another than it was. The next request asks, at most once a second (78), and doesn't wait: it and those that come meanwhile are answered as before. One run at a time | | the architect (39) |
| 139 | A run again is given what `on start call X size=%size%` read when the server started. What was added on the running server stays, and holds at its address over the setup's | | the architect (39, 60) |
| 140 | `host`, the ports, the certificate's path and `connection.concurrent` are read as the ports open. When a run again sets another `http.port` or `connection.concurrent`, the `error` channel says that it takes a restart | | the architect (39, 126) |
| 141 | A turn is for what runs a goal: it is waited for before an app is made, and given back when the app goes, work it started `in parallel` with it. A file with no event needs none, and one with an event has it while the event runs and not while the file is sent, or a few slow films would keep every page out. Who waits longer than `request.wait` gets a 503 with `Retry-After: 1` | | the architect (35, 113) |
| 142 | The load test is a part of `Tools/Bench`, run by itself and never in a review's ordinary run. It says the default of `request.concurrent`, and whether 10,000 connections hold. http/2 goes to the backlog instead of being measured here | | the architect (35, 126, 128) |
| 143 | `%!webserver.route["/order"]%` is the route at the address as the step wrote it; where several methods have one, the GET's, and `["POST /order"]` names another. What no route answers is counted nowhere: strangers ask for made-up addresses all day, and they would hide the app's own numbers | | the architect (41, 42) |
| 144 | A route that nobody has asked holds nothing for its numbers, and what is too old is let go: routes can come from a table with thousands of rows | | the architect (41, 77) |
| 145 | A request takes one setup as it arrives, and its route, its events, its settings and its app are all that one's, however long it waits for its turn. Else a request that waited could run an old route after its guard was gone | | the architect (the test designer's finding) |
| 146 | The turns are the server's, one count for all its setups. A new `request.concurrent` holds from the new setup on: when it is lower, nobody new gets a turn until enough of those running have ended | | the architect (the test designer's finding) |
| 147 | No turn is held for a visitor who sends slowly: what a request sends is read before it waits for its turn, up to the server's `request.size` (16 kb). What a route with a larger size of its own takes beyond that is read as the goal asks for it, with the turn. `request.timeout` runs from when the route is picked, so it holds the sending too; whoever hasn't sent it by then gets a 408, and no goal runs | | the architect (the test designer's finding). It fits stage 3, where a signature is checked before the goal and needs the body whole |
| 148 | Every request asks whether the setup changed (138), one for a file and one with no route too. That one is answered as before, and the next one by the new setup | | the architect (the test designer's question) |
| 149 | What runs the setup again is a goal that changed, never a file or a table it read: an app whose routes come from a table adds them to the running server (4) when it changes the table. The docs say it | | the architect (the test designer's question; 39 says "any goal file") |
| 150 | Counted is what was let in: its goal ran, its file was looked for, or it waited too long for its turn. What is refused before that (401, 403, 405, 408, 413) is over in no time, and strangers could pull `p50` down with it. A route put in the place of another at its address and method goes on with its numbers, and one removed and added again starts over. A file's time runs until it starts to go out, so a slow visitor's line isn't in it | | the architect (41, 143; the test designer's questions) |
| 151 | A goal that asks its own server while every turn is taken waits like anybody, and gets a 503. Nothing is built for it; the docs say it | | the architect (the test designer's question) |
| 152 | The two core pieces stage 2 built beyond 68 stand: `origin/server.cs` (the server's app lives as long as the server) and `app.Settle`, internal (a request waits for work it started `in parallel`) | "Yes" | Ingi |
| 153 | `return`, `end goal`, `cancel it` and `redirect` are one thing with different levels. `cancel it` ends every goal up to the event, and what the event came before doesn't happen; a `return` with enough levels to pass the event cancels too. The word `cancel it` stays, and `end goal` builds to `goal.return` | "so cancel it is like 'end goal and request', I feel like return, end goal, and cancel is all the same with different level?", then "Yes" | Ingi |
| 154 | A `before request` that ends with a status of 400 or more ends the request | "It should end and give user to he error" | Ingi |
| 155 | `.ico`, `.mjs`, `.wasm`, `.vtt` and `.webmanifest` get their type, one `[Format]` line each, on by default. This approves the golden | "Yes" | Ingi |
| 156 | A route's own parameters are read once, when the step runs, and an example never passes the address's values: `add route "/product/%id%", call Show` | "You should NOT need to define %id% in Show" | Ingi |
| 157 | Visitors share a step with `cache for …` when all it uses is written in the step, else it stops and asks for a key. A run of its own after stage 8, the core piece shown to Ingi first | "Yes" | Ingi |
| 158 | The default error pages are the four designed (`plan/error-pages/`) | "Error page is fine" | Ingi |
| 159 | An app's own `/system/error/404.html` or `500.html` replaces the built-in page, with no setting, and the app's layout goes around it. The built-in pages stand alone | "Yes", "Yes" | Ingi |
| 160 | Each page's goal says its own data source. Nothing is built, and the database's decision 61 stands | "C" | Ingi |
| 161 | The layout puts the page where `{{ main }}` is, and reads the variables the page's goal set before its first `write out` | "Yes" | Ingi |
| 162 | Stage 7 is through (31d5ef2a20): codeanalyzer and security pass, no critical or high. F26 (a large page read slowly holds its turn), F27 (a visitor can skew the numbers) and F28 (the window between two setups) are low and stay in the backlog, as do the two things security saw beside them (`after request` waiting for a turn with no limit; a setup goal that never ends) | | the architect |
| 163 | F25: a body still arriving under a turn may hold at most half of `request.concurrent`. The next such request waits `request.wait`, then gets a 503, and pages keep their turns. No new setting. A minimum rate was not enough: 240 bytes a second holds a turn for the whole 30 s | | the architect (security's finding) |
| 164 | What stage 7 cost a root app: 48 KB at birth and 58 KB a request over stage 6, for its new types, once for each process. A sub app is as it was. It stays, as in 136 | | the architect (measured by the codeanalyzer, v17) |
| 165 | "N levels up" counts the goals above the one the step is in: 0, the default, ends this goal, 1 this one and the one above. `end goal and previous` is 1 | "0 is the goal we are in (default), 1 = end this goal and the above in the stack" | Ingi |
| 166 | An event may hold `cancel it` as its action: `before request "/admin/**", cancel it` | | the architect (the builder's question) |
| 167 | What a `cancel it` gives in a step's place is stored as it is, never turned into the type the step's own answer would have had | | the architect (the builder's question) |
| 168 | `--debug` makes no visitor a developer: only a step does (`set user as developer`). Under `--debug` System is one, so the details show on the `debug` channel. Replaces the `--debug` part of 31 | "no on --debug, that is set by step, but --debug, would enable it on system I think so we could see it in the console(or wherever debug channel goes)" | Ingi |
| 169 | `goal.return`'s option is `Level`, the levels above, in place of `Depth`: every built plain `return` holds a frozen `depth: 1`, which would silently end the caller too. A run passes over it, an old `Depth=2` a step wrote is refused with "rebuild the goal", and the 61 built files here are built again | | the architect (the coder's question) |

### How each is met (the architect's, where nothing else is said; 58 to 64 settled what was leaning here)

- **One event for serving requests**, in place of v0.1's nine `on …` options (Ingi: "we would probably have one event there for serving requests"). How 8 and 9 are met (the architect's suggestion): `before request` with no path is the dynamic request's, one a route's goal answers. A static file runs nothing and makes no app (a request app costs about 2 ms and 244 KB, `Tools/Bench/record.md`), unless the event names its path: `before request to /video/* on %webserver%, call CheckAccess`. The first wording, `before each file in /video/*`, got a "Maybe" from Ingi.
- **A static file has a route too:** `add static route "/img/*" to %webserver%`. The server answers only what has a route, a goal's or a static one; anything else is 404. A static route is added, changed and removed while the server runs, as any route (4). Goals and dot folders are never served, also inside one. Asked 2026-12-29.
- **`robots.txt`, `sitemap.xml` and `/.well-known/*` need a route like any other** (Ingi asked how they're allowed; the architect's suggestion): `add static route "/robots.txt", "/.well-known/*"`, one step for several, a file or a folder; `add route "/sitemap.xml", call …` when it's made from data. Nothing is open by itself (12). `.well-known` is the one dot folder a static route may name. A static route can give a content type (some of `.well-known` has no file ending; v0.1 answers those 404). Asked 2026-12-29.
- **Wildcards are plang's own** (the path glob): `*` stops at a folder, `**` goes into the folders under it. A check on `/video/*` doesn't cover `/video/2026/film.mp4`; `/video/**` does.
- **13 holds for a page's goal too** (the architect's suggestion): the server that called it is the one the request came to, so an admin page writes `add route "/summer", call /page/Summer`. A page on another server names the one it means by its host: `to webserver plang.is`. With no server calling and none named, the step is refused; it never picks one, as v0.1 does (`default`, else the first). Asked 2026-12-29.

- **How 18 is met** (the architect's suggestions):
  - `%!user%` is a shortcut goal, as `%!event%` is: `return %!app.actor["user"]%`. `data` on the actor is new on the locked core, and it is Ingi's own.
  - The body isn't read until it's used, as `http.request`'s answer isn't. How it came is on the user, not here (43). A file in a form is a field of it. A signed request's signature is the Data's own, so `%!user.identity%` is who signed `%!user.data%`.
  - **The query (19):** `/search?q=shoes` has no body, so the query is the data; with a body, the body is the data and the query is in the address, `%!user.path.query%` (45). Mixed, a url could add a field to a body the caller signed or a program checked.
  - `%Identity%` today is the asker's actor's, so in a goal run as System it's the app's own (`code-modules.md`). As a shortcut to `%!user.identity%` it is the caller's there too, and `%MyIdentity%` stays the app's. To confirm.
  - Agreed earlier with Ingi (backlog, the schema entry): `set %form% = %!user.data% as createUser.schema.json`, and an empty input from a form is null. `docs/modules/variable.md` and `schema.md` still say `%request%`: for the docs pass.

- **How 20 is met** (the architect's): the server makes `%!user.data%` before any goal runs; the signature, and so `%!user.identity%`, is the only difference. It asks two things of plang's js: a link's query is sent as the data, its values as text, as a browser writes them (`page=2` is "2", never 2), and the address stays in the address bar so it can be copied. What plang.js signs is the method and the address with the data (v0.1 binds a signature to both); a goal reads the address at `%!user.path%` (45), not on the data. An unsigned page load is not only the first one: v0.1 measured that a hard reload goes around the service worker, and that Chromium loads a returning visitor's page twice, once unsigned (`Documentation/patterns/FirstPageLoad.md` on `main`); search engines and link previews never sign. So opening a link must not change anything.
- **How 21 is met** (the architect's): the event of 9 with one new action of the module's, which a goal can also have as its own step. A route added later under `/order` is covered. Not a plain `throw …, status 401`: a 401 also comes from an API the goal calls, or a missing llm key (`MissingLlmKey`), and those aren't the visitor's.
- **A signature on everything is out** (Ingi, 2026-12-30: "What if we always require signature? We can't do that because search engines don't have that capability. Okay, scrap that idea"). What stayed is 24: reading is open, sending is signed. Search engines, link previews and a first visit only read (GET), and plang's js signs all it sends, so a POST could need a signature with nothing written; it also stops another website from posting a form in the visitor's name, since it can't sign. The exception is a sender that isn't plang, as a webhook, and its route says so: `add route "/webhook/github", POST, no signature, call /webhook/Github`. A private page (a GET) is said by path (21). The word `no signature` is the architect's.
- **A route's line is its path and its goal** (the architect's suggestion): GET and the size have a default (`%!webserver.setting.request.size%`), and a line says only what differs: `add route "/photo", POST, max 20 mb, call /photo/Save`.
- **What an unsigned request gets where a signature is required** (Ingi asked how it was envisioned; the architect's suggestion): a 401, and the goal doesn't run. To a browser opening the page (a GET that accepts html) the 401's body is a small page with plang's js: it makes the key when the browser has none, asks the same address again signed, and shows the answer in its place. Once only: a signed request that is refused too (a clock that is wrong) shows why, so it never loops. Any other caller, and an unsigned POST, gets the 401 as an error. A brand new visitor comes back with an identity nobody knows, so what they see is the goal's to say. The app can have a page of its own in place of plang's. Cost: one more round trip, on a first visit or a hard reload.
- **How 23 is met** (the architect's): a value with a type comes before one without. The same path and method is the same route, and the new one replaces it, as in v0.1.
- **How 22 is met** (the architect's): `/product/abc` doesn't fit `%id%(number)`, so it's a 404 and the goal never runs, as in v0.1. For the plan: `%id%` in that step names a variable to be made at each request, so the step mustn't read it when it runs. Upper and lower case are the same and a slash at the end is optional, as in v0.1.

- **How 25 is met** (the architect's; as v0.1's `render "x.html", navigate` with a default layout, `Documentation/patterns/PageLayout.md` on `main`): the layout is set once, in the goal `on start` calls (`set layout "/ui/layout.html"`), and a page's goal writes out only its own part. Opened in the browser, signed or not, the answer is the whole page: the layout with the part in it. Clicked on a page that is open, plang's js asks, gets the part alone and puts it in its place. What decides is who asks, the browser or plang's js, never the signature. The goal doesn't know which (as 20). Runtime2's `ui.render` has no layout and no target today, so this is new.
- **How 26 is met** (the architect's):
  - A page is the answer to a GET that names no element: it goes in the layout's main part, and the client shows the address it asked for. A POST leaves the address, since nobody can open it, unless the goal says `navigate to`.
  - After an order: the goal writes out the order's page and says `navigate to "/order/%id%"`, in the one answer, with no second request. The address must be a page's (a GET route), since Back and a copied link ask for it.
  - `#name` in a step is already an element of a page (`os/system/modules/ui/element.notes.md`).
  - v0.1 does the same: its client pushes its own url for `navigate` and the given one for `navigate to %url%`, and `redirect` is a 302 to a browser and a message to plang's js. A filter that should be in the address is the page's own GET (`/search?q=shoes&color=red`), which sends the main part whole.
  - For the plan: `navigate to` on a page the browser opened itself, where plang's js isn't loaded yet; and v0.1's `replace state` (the address changes with no step back).
- **How 27 is met** (the architect's): what decides is that plang's js asks (it says so in `Accept`), not the signature. The service worker signs page loads too, and those need html: v0.1 answered them with a message once, and the page was blank (`Program.cs`, `Redirect`). Runtime2's name for the format is `application/plang`; v0.1's client asks for `application/plang+json`. To anybody else, what was written out says what it is, with nothing on the route: a rendered `.html` is html (25; it's already html in runtime2, `docs/modules/ui.md`), a list or a dict is json, a text is a text, escaped when it's put in the layout.
- **How 28 is met** (the architect's): v0.1 does both: `send 'file.pdf' to user` sends the file with its own type when nothing has been sent yet, else in plang's format in pieces. A film served as a file is sent in parts there too (206, `RequestHandler`), so it plays while it loads; only its `StreamFile` step gathers every piece first (`StreamHandler`, `handleEnd`). The architect said all of v0.1's video waits; Ingi doubted it and was right. A small file beside other output rides in the Data.
- **How 29 is met** (the architect's): any other error gives a general text and the error's `Id`, and the whole error goes to the `error` channel under the same `Id` (40). The backlog's `GoalNotAllowed` item (the names stay out of the answer) is met by this. The app's own pages are files: `/system/error/404.html` in the app's folder, as `os/system/error/Show.goal` already picks a template by the status, and an app's own `/system/` file comes before plang's. The pages that ship: a design for Ingi to look at comes with the plan; each stands alone (no file from elsewhere, no plang.js needed), since a 500 can be the layout's own fault. When plang's js asked, the page the user is on stays and the message is shown on it.
- **Why 31 is on the user** (the architect's): beside `%!user.identity%` and `%!user.data%` (18), and `set user as developer` is an ordinary set of it, with no new action. Not on `app.debug`: that is how the app runs, there only when the run debugs, and it writes what each step does; a developer is who is looking. Each request is an app of its own, so it ends with the request; what a caller sends is under `%!user.data%`, so they can't set it. Run with `--debug`, the user is a developer from the start. It is a member more on the actor (locked core), as `data` is. An error before the step runs, or in it, gives the number (29).
- **How 32 is met** (the architect's): `%!user%` is the same through the whole request, as `%!error%` and `%!event%` are plang's. Day to day it is hardly written: `%Identity%` is the shortcut for who is here (18), `set user as developer` is a step, and `%!user.data%` is what is left. `%!user.name%` answers "User" today (the actor's own name), so the build should tell whoever meant `%user.name%`.
- **How 33 is met** (the architect's): `start webserver, host plang.is, port 443, certificate "…/fullchain.pem", key "…/privkey.pem"`. A new file is used for the next connection; one that can't be read is told in the log and the old one stays. v0.1 reads it once, at the start, so each renewal needs a hook that restarts the app, and another that gives it read access (`Documentation/RunningOnAServer.md` on `main`). On one's own machine it's left out: a browser signs on localhost without https. For security: a file outside the app needs a permission, which is the whole app's, so its goals can read the key too.
- **How 34 is met** (the architect's): `http://plang.is` and `https://www.plang.is` go to `https://plang.is`, the path and the query kept, for good (301), with nothing written. In plang it matters more than elsewhere: the browser keeps the key for one host, so `www.` and without are two identities (v0.1 says so where it does it, `RedirectWwwToApex`, false there). v0.1 sends http to https too, but nothing listens on port 80. A `www.` address needs to be in the certificate. Certbot can then not take port 80 itself (`--standalone`): it writes its check into the app's folder (`--webroot`), served by `add static route "/.well-known/**"`; Let's Encrypt follows the redirect. When port 80 can't be opened the server starts anyway and says so in the log.
- **How 35 is met** (the architect's): `%!webserver.setting.request.size%`, `.timeout`, `.concurrent`, `.wait`; `add route "/photo", POST, max 20 mb, call …`, `add route "/report", timeout 5 min, call …`. A size that is given and is over is refused before anything is read, and one that isn't given as soon as 16 kb have come (413); v0.1 reads the whole body first, and checks only a given size. The log says which route it was and what to write (`max 1 mb`), since a long text in a form can go over. Over the time: the goal is stopped, 503. No turn: 503. A limit per caller is left out of the first version.
- **How 36 is met** (the architect's):
  - `%!webserver.setting.proxy%`, the proxies that are believed about the caller's address and about https. With none, `X-Forwarded-For` is ignored, since anybody can write it. Behind a proxy that isn't named, `%!user.ip%` is the proxy's, and with https ended at the proxy 34 would send people round in a circle, so the log says it. v0.1 calls `UseForwardedHeaders` with no options, which believes nothing, and a step can read a header the app names (`GetUserIp`).
  - `%!webserver.setting.origin%`, the other websites whose pages may call this one from the browser (CORS). A browser refuses it with none named. v0.1 has nothing for it.
- **How 37 is met** (the architect's): identity, data and developer are all on the user by a dot (18, 31), so the address is too. Alone it is the address as text; `.ip4` and `.ip6` are the address in that form, `.proxy` the proxy it came through, the word its setting has (36), where Ingi said "forwarder". One connection has one address, so one of `.ip4` and `.ip6` is usually empty. A type of the module's own.
- **How 38 is met** (the architect's): the browser keeps the file and asks each time whether it changed (`ETag`, 304), as in v0.1, so a new version is seen at once. A route may say how long the browser needn't ask: `add static route "/img/**", cache 30 days`. A file whose path has an event (9) is kept by that user's browser alone, never by a proxy in between (`private`), or the next one would get it without the check. With nothing written: text files (html, css, js, json) are sent compressed, an image or a film never, since it already is; and a part of a file is sent when a part is asked for (206), as in v0.1. One file: `add static route "/css/**"` and `add static route "/css/font.css", cache 1 year`; the exact path wins (23). A pattern works too, `/img/icon-*.png`. An event is found by the path, whichever route serves the file.
- **How a stop is met** (the architect's; part of what 39 said yes to): on Ctrl+C, a service being stopped or restarted, or a step `stop webserver %plang%`, the server takes no new requests, lets those that run finish for up to 30 s (a setting), then ends. Runtime2's console handles only Ctrl+C today, not the signal a service is stopped with (SIGTERM); that part is the console's, not the core's.
- **A new version: the snapshot looked into** (Ingi, 2026-12-30: "Can you look into the snapshot feature? If that could possibly help with the deploying a new version"). It isn't used for it; why:
  - **It doesn't close the gap.** A snapshot holds a run (its variables, its events, where it stands), not the open port and not the browser's connection (`Documentation/v0.2/snapshots.md`). And a resume goes on at the saved place by its number, in the goal as it is now: after a new version step 3 may be another step, and it goes on with a warning. The stopped action runs again, so a payment cut in the middle could be made twice. A run is saved by its own step, never from outside, and not from inside a task.
  - **What it's good for:** a run that waits for an answer (an `ask`) is a signed snapshot already, so by the docs it can go on after a restart; and a long job can save itself between its parts, the app's own choice.
  - **What was found on the way: a changed goal is taken without a restart.** The goal list reads a `.pr` again when its file has changed, for the next request's app too (`AGoalChangedOnDisk_IsReadAgain`, run 2026-12-30, green). A request keeps the goals it has loaded. **By reading, not run:** a goal *called* by another is answered from the held ones without that check (`goal/list/this.cs`, `Find` before `Load`), so a new version is taken in part. A test first, then the fix; a behaviour fix inside the core, no new member.
- **How 39 is met** (the architect's):
  - The called goal that stays old (above) is a test and a fix on this branch, since 39 says any goal file.
  - The `on start` goal is a goal file too, so a change in it or in a goal it calls makes the server run it again: the new routes and events are gathered first and take the old ones' place in one go (5), never added beside them, or `before request, call LoadUser` would run twice. When it fails, the old ones stay and the error is written, as with a certificate that can't be read (33). Routes a goal added on the running server (4) aren't its own, so they stay.
  - The next request asks whether the files changed, as a goal's load does already; no watcher on the folder.
  - A request keeps the goals it has loaded. While files are being copied, one that comes in just then can meet a new goal and an old one.
  - The start step itself (host, port) and a DLL need the process restarted.
- **How 40 is met** (the architect's): runtime2 has the channels `output`, `error`, `input` and `debug`, and no log, so what the server has to say by itself (a certificate that can't be read, port 80 not opened, a route's size gone over, a runtime error with its `Id`, 29) goes to `error`; an app points it elsewhere as any channel, `set error channel as SaveError`. One line for each request isn't written, except with `--debug`; an app that wants it binds `after request, call SaveRequest`, which runs when the answer has been sent, so nobody waits for it. It needs the answer's status and the time it took, whose names are the plan's. v0.1 writes two lines a request at its information level.
- **How 41 is met** (the architect's): `error` is the 500s, and the times are in ms.
  - **Kept from v0.1** (`RequestMetrics` on `main`): no time is kept, only a count in one of 51 slots, each 25% wider than the one before, so a request costs a few additions and an answer adds up slots, never sorts. It's close, not exact (within its slot). By minute for 24 hours, and by route for each hour, at most 200 routes; about 2 MB when full, by calculation.
  - **Changed: static files are counted apart from goals.** v0.1 puts them in one total, so a page's 30 files, each a millisecond, pull P50 down and hide a slow goal.
  - **Added:** P90; v0.1 has P50, P95, P99 and max.
  - A route is counted by its own path as written (`/product/%id%`), never by what was asked, and all 404s in one, or anybody could fill the memory by asking for made-up addresses.
  - A route counts its own requests and the server its total (OBP: the element the question is about), in place of v0.1's static class.
  - The time runs from when the request came in until its answer was sent, the wait for a turn (35) with it.
  - Kept in memory: a goal file's reload keeps them, a restart starts over. An app that wants them longer saves them from a goal on a timer; hours' P95s can't be averaged into a day's.
- **How 42 is met** (the architect's): `%!webserver.metric.hour.p95%` (the last hour), `%!webserver.metric.day.p95%` (the last 24 hours), `%!webserver.route["/search"].metric.hour.p95%`. Each route counts itself, a static one too (`%!webserver.route["/img/**"].metric%`); the server's own are its goals', so the files need no word of their own. Not on `app`: each request is an app of its own, whose `%!app…%` is gone with it. `app.diagnostic` (Ingi's idea of 2026-11-03, a draft: `.bot/bench-notes/codeanalyzer/diagnostic.md`) is off until turned on and measures goals, steps and actions; when it's built it shows these from here and takes the type that counts.
- **How 43 is met** (the architect's): `%!user.header["User-Agent"]%`, singular as `ip` and `cookie` are. The method needs no word at first: the route says it (`POST`). What the server puts on a request's user (`data`, `ip`, `cookie`, `header`, `path`) can be properties added to it, as a program adds its own (`actor.property`), so the locked actor gets no new member for them, and a console's user has none of them; by reading, to be tried.
- **How 45 is met** (the architect's): `%!user.path%` is `/product/5`, `.query` is `page=2&sort=price` and `.query.page` one of them, `.url` the whole address, a plang `url` (for a link in an email). `query`, not `query string`: one word, as `ip.proxy` is.
  - A type of the module's own, never plang's `path`: that is a place, so `/product/5` would be a file in the app, `if %!user.path%` would look for it on disk and `read %!user.path%` would read a file the caller chose.
  - A goal still reads what was sent in one way, `%!user.data.q%` (20). The query in the path is for what stands in the address beside a body (`POST /order/create?from=mail`), and for writing down what was asked.
  - plang.js sends its requests with the address as the address bar has it, or the query in the path would be there on a first visit and gone on the next (20's rule).
- **How 46 is met** (the architect's): three headers, each replaced on a page by `set response header` (44):
  - No other website can show a page of this one inside its own (`Content-Security-Policy: frame-ancestors 'self'`). It matters more in plang: the browser signs with the visitor's key by itself (24), so a page laid invisibly under somebody else's button would have the visitor's click signed.
  - The browser takes a file as the type the server says, never guessing (`X-Content-Type-Options: nosniff`), so a picture somebody uploaded never runs as a script.
  - With a certificate, the browser is told to use https at once for the next 30 days (`Strict-Transport-Security`), so the first unsafe `http://` step (34) happens once. Not a year, as many have it: it can't be taken back from a browser that has it.
  - Left out: which scripts a page may run (the rest of `Content-Security-Policy`). It depends on what a page loads and breaks many when it's wrong, so it's the app's, by `set response header`.
- **How 44 is met** (the architect's): three steps of the module, `set response status 201`, `set response header "X-Robots-Tag" to "noindex"`, `set cookie "theme" to "dark", expires in 30 days` (and `delete cookie "theme"`; read as `%!user.cookie.theme%`, 43). Not options on `write out`: that writes to any channel, the console too, which has no status. With none said it's 200, and an error's own status when one is thrown (29). A cookie is for this site only, over https, and a script on the page can't read it, as in v0.1 (`HttpOnly`, `Secure`). They go before the page, so a step that comes after `write out` has begun to send fails and says so; v0.1 has the cookie set by plang.js then, and nothing for a browser without it. Who somebody is never comes from a cookie: that's `%!user.identity%`. The words are to be measured with the builder, since `set …` is `variable.set`'s.
- **How 47 is met** (the architect's): plang.js shows each part as it comes, within the route's time (35). Status and headers go before the first (44).
- **How 48 is met** (the architect's):
  - `write out %message% to #chat, to identity %friend.identity%`; `…, to everyone`; `…, to everyone on page "/product/%id%"`; `subscribe to page` in the page's goal. In C# it's `output.write` as it is, on another channel: the server's connections answer the channel for an identity, for all or for a page. The words are to be measured with the builder.
  - **The server holds a list of connections, each with its identity and its page,** never a dictionary with one for each identity. v0.1 has one: a second tab's connection finds the first there and keeps that one, so only the first tab gets the message, and when it closes the identity is taken out though the second is still open (`HandlePlangPoll`, `DoPoll` on `main`; by reading).
  - **Why `subscribe to page` is a step, and the page isn't taken from what the browser says:** anybody could say they are on `/admin/orders` and get what's sent there. The step runs in the page's goal, after its events let the caller through (21).
  - What is sent is made once, with the sender's variables: everyone gets the same, and a template with `%user.name%` would show the sender's name to all. For the docs.
  - Somebody who isn't connected doesn't get it, and nothing is kept: an app that needs it saves it too.
  - A connection holds no request's turn and has no 30 s limit (35), and no app: the request's app is gone, only the answer stays open. A ping each 20 s, as in v0.1.
  - Not asked for, left out: goals that run when somebody connects or leaves (v0.1's `on poll start`).
  - A hard reload's page comes unsigned to somebody who has a key, and v0.1's `on poll start` fills in their parts: here plang.js asks for the page again, signed.
- **How 50 is met** (the architect's):
  - `subscribe to page` runs in the page's goal, after its events let the caller through, and puts a signed note in the answer: which page, for whom (when the request was signed), until when. plang.js hands it over, the server checks its own signature and adds the page to that tab's connection.
  - One message does both: plang.js sends the notes of the page as it is now, and they take the place of those the connection had. A page with none is the unsubscribe. A part of a page changing (`to #cart`) changes nothing. A closed tab is a closed connection, so it's gone with it. No step for it.
  - Nothing is on the server until a note comes back, so a crawler leaves nothing. After a lost connection or a restart of the server plang.js sends the notes again, so no subscription is lost.
  - A note is good for a day; after that plang.js loads the page again, so somebody who lost their access stops getting it. It's sent more than once by design, so it's signed as something kept, not as a message that counts once (the backlog's "A kept snapshot" asks the same of signing).
  - **What counts as the same page** (Ingi, 2026-12-30: "So it's only the path, it's not the query string, is it? And what if path is written in multiple ways for the same product?"; the architect's answer): the path alone, never the query, so `/product/5?ref=mail` is `/product/5`. The key is the path as its route reads it (22): its fixed words whatever their case, a slash at the end or none, a value as its type reads it (`05` is 5 for a number), a text value exactly. The sender's path goes through the same route, so both sides say it the same way, in one place. Two addresses for one thing (`/product/5`, `/product/nike-air`) are two pages to the server: there the goal says its own key, and the sender needn't know the addresses. The same where the query decides what's shown (`/search?q=shoes`).
  - **The key** (51): the page's own path when none is said, `/product/5`, so the id is in it. A key of one's own, `subscribe to page, key "product-%id%"`, when the path doesn't say it, or when several pages show the same thing: the product's page, the search and the cart all take the new price from one `write out`. A goal can subscribe to several. The sender says the same key, `to everyone on page "product-%id%"`.
- **The transport** (Ingi, 2026-12-30: "It's also a question now if long poll is the solution or if we should have WebSocket, but that's a technical decision we just have to make together"). Decided: 49. Why: v0.1's way is one signed request whose answer stays open and the server keeps writing to. What's needed is from the server to the page; from the page there are requests already, signed, with routes, events and limits, and a socket would be a second way in that needs all of that again. A browser's `WebSocket` can't send headers, so it couldn't be signed as a request is. plang.js reads this format already. A cost: on http/1.1 a browser has six connections to a site and each tab takes one; over https it's http/2, where they share one, so it's met on one's own machine only. A socket is better where the page sends a lot, quickly: a game, writing in one document together. The steps are the same either way, so it can be changed under them.
- **How 52 is met** (the architect's):
  - `ask "terms.html", keep %order.id%, on callback call LoadOrder, write to %answer%`. `keep` is v0.1's word (`ask … to %peer%, keep %taskId%`, beside its `call back data`), and plang 2's `ask` has the slot already: `Variable`, "names of variables whose current values survive into the suspend … Empty list = no extra state crosses" (`module/output/ask.cs`). `%order.id%` comes back under its own name, and `LoadOrder` reads the row over it.
  - Today a message channel's `ask` takes the whole snapshot (`channel/type/message`, `docs/modules/output.md` "Carrying state across the suspend"): on the web that is replaced, and the docs with it.
  - What the request brings again is there without `keep`: `%id%` from the path, `%!user%`.
  - A step after the `ask` that uses a variable neither kept nor loaded stops with `VariableNotFound`; in v0.1 it was empty and went on. On the console the variables are still there, so the same goal can work there and stop on the web.
  - A callback counts once (a double click on "Confirm" is refused, as in v0.1), and only for who was asked, when the page was signed.
  - A goal file that changed while the user read the page (39): the step at that place may be another. v0.1 finds the goal by its hash, so a changed one isn't found. Here the question is asked again.
- **How 53 is met** (the architect's): the callback is made through the app's own encrypt, whose name and shape are the encryption branch's. Until that is merged the plan's order says so: nothing with `keep` is released readable.
- **How 54 is met** (the architect's):
  - Plang 2's resume goes on outward through the callers already, `test/plan/snapshot/module/snapshot/resume/FreshAppGoesOn`: three goals deep, saved in the innermost. A callback gives it the same places, without the variables.
  - **Each goal says what it needs back, on its own step** (56): the callers' variables are gone too (52), and `AcceptTerms` can't know what `Create` needs. So `keep` and `on callback` go on the step that calls as on the `ask`: `call AcceptTerms, on callback call LoadProduct`. Each runs when the run comes back to its goal, not before.
  - An `ask` inside a loop: the list the loop was going through is gone, and it never worked over a channel that can't wait (backlog, "An ask inside a loop's item"). On the web it's refused, and the error says so.
- **How 55 is met** (the architect's):
  - For each goal: its path, the step's number, and a short hash that says whether the goal changed (v0.1 has the whole hash, 64 characters). Then what is kept, who was asked, until when, and one signature over it all. About 400 characters for three goals and an id, by estimate, not measured.
  - No names of fields and nothing the server can find again itself (its own key, the goal's name beside its path).
  - The app is both who writes it and who reads it, so what encrypts it can also prove it wasn't changed (AES-GCM, 28 bytes), in place of a signature (64 bytes and more). For the encryption branch.
  - **The limit** (57): An `ask` whose callback is bigger stops and names what is big (`%order% is 14 kb: keep %order.id% and load it again`), so nobody ends with a ViewState without knowing.
- **How 65 is met:** nothing is built for it here. An html template escapes every value it writes (`docs/modules/ui.md`, "HTML Encoding"), wherever it came from, and a text written to an element with no template is text, never html (27). The rest, and why it isn't cleaned on the way in, is in the backlog under `clean`. For security's review: a link whose address a visitor wrote (`javascript:…`), which escaping doesn't stop.

### The collision check (2026-12-30, all 65 read against each other)

| Decisions | The clash | How it's met |
|---|---|---|
| 21, 43, 45 | The address was a property of the data (so that it's signed) and is now on the user | plang.js signs it as before; it's only read elsewhere |
| 29, 33, 34, 35, 36 against 40 | "In the log", and there is none | The `error` channel, everywhere |
| 47 against 25 | Each `write out` goes at once, and a page the browser opened has a layout around it | The layout's start goes with the first `write out`, its end when the goal is done. A write to an element on such a page (`to #status`) goes in the page as a piece plang.js puts in place when it has loaded |
| 47 against 29 | An error after the page has begun to go can't change its status any more | The error is shown on the page, and it's still a 500 in the server's numbers and on the `error` channel |
| 46 against 44 | An app that sets its own `Content-Security-Policy` for scripts loses "no other website shows my page" without knowing | The server also sends `X-Frame-Options: SAMEORIGIN`, which a browser follows until the page's own header names who may (`frame-ancestors`) |
| 39 against 4 | `on start` runs again when its goal changed, and routes were added on the running server | Only what `on start` added is replaced |
| 39 against 52 | A goal changes while the visitor reads its question | The callback has a short hash of each goal; when it doesn't fit, the question is asked again |
| 57 against 35 | A callback comes back inside a request of at most 16 kb | 2 kb leaves 14 for the answer |
| 35 against 48 | A goal has 30 s and a turn, the open connection has neither | The connection is no goal: its request's app is gone, only the answer is open |
| 24 against 65 and forms | A POST needs a signature, a plain html form can't make one | plang.js sends every form; a sender without it needs `no signature` on its route (61) |

### Found while checking (settled by 66 and 67)

- **The browser's key and plang 2's are of two kinds.** v0.1's client signs with ECDSA P-256 (`js/plang/src/crypto/ECDSASigner.ts` on `main`); plang 2 checks Ed25519 only (`module/signing/code/Ed25519.cs`). So today nothing a browser signs can be checked, and 18, 21, 24, 48 and 52 stand on it.
  - Ed25519 in the browser: Chrome 137 (May 2025), Firefox 129, Safari 17 and later (caniuse); Samsung Internet's is listed as not supported or not listed, and older phones have none.
  - The architect's suggestion: the browser keeps its P-256 key, and plang 2 learns to check it: a second provider beside `Ed25519`, taken by the algorithm the signature names already (`type/item/signature/this.cs`, `Algorithm`). Every browser can, and somebody who has a key from a v0.1 site is the same person when that site moves (the identity's text must then be the one v0.1 wrote in the site's tables: to be checked). An app's own key stays Ed25519.
  - Ingi's "p256 is no longer recommended" (2026-12-22) was about encryption's new key.
- **plang.js isn't in plang 2.** v0.1's is about 5,000 lines of TypeScript, still worked on (`js/plang` on `main`, last commit 2026-11-27). The architect's suggestion: bring it over and change it, never written anew: it holds what was learned the hard way (the key's storage in each browser, the service worker, the pages it got blank).
- **The build is cut in four branches** (the architect's call; a large branch is cut into small ones): (1) the server without plang.js: start, routes, the request and `%!user%`, signatures checked, static files, certificate, limits, errors, reload, metric; (2) plang.js and pages: layout, parts, address, the signing page, streaming; (3) the open connection: 48 to 51; (4) `ask`: 52 to 57, when encryption is merged. The heavier way for all four, with security in from the design on: it's what comes from outside, and signatures.

### The plan is written (2026-12-30): `plan/start.md`, with its index of tests beside it

Ingi's go came the same day (68, 69). What came up while it was written, all by reading:

- **The server has an app of its own** (the architect's), between the app that starts it and each request's. An event is held on the actor that bound it, so two servers in one app would share each other's `before request`; and a reload is a new such app in the old one's place. `ConfigureWebserver` therefore doesn't see `Start`'s variables: it's given what it needs.
- **What a signed request is** (the architect's, on Ingi's rule of 2026-06-15 that signing is the border's, keyed to `application/plang`): a Data in plang's format whose properties say the method and the whole address with its host; the body when there is one in that format, else the header `X-Signature`. This replaces, in the note on 20, that only the method and the address are signed.
- **A hole closed on the way:** `read https://…` signs method, path and body, not the host (`type/item/path/http/this.cs`, `Sign`), so a website could send the request on to another and be taken for its signer. Nothing checks these signatures today. `http.request` with a plang body names no address at all.
- **A server with no `host` answers this machine only,** and never takes its name from the request's `Host` header.
- **Each app has its own cache** (`app/this.cs`, `_cache`), and it is where a used signature is remembered: a request's app has to use the starting app's, for that and for `cache for 10 min`.
- **A setting made while running doesn't reach a sub app.** Ingi's rule from `windows` ("if sub app ask for setting and is unset, then get it from parent") comes along, since a page needs it.
- **Ingi's yes to the six rows** under "The locked core" in the plan: 68.

### Before stage 1 was sent (2026-12-30)

- runtime2 (bd90c71a3) is merged in, with no conflicts, and the code the plan names was read again.
- **A seventh doubt:** an event runs only a goal call or a clause (`EventNoGoalCall`), and `require signature` is neither. The way with nothing new in the core is a goal that ships with plang.
- **A request's signature lasts 5 minutes, whatever it says** (the architect's). A signature dated 2099 is good until then today (the backlog, "A signature made in the future is taken").
- **Stage 1 has a little code after all:** the actions' names, options and teaching, each answering `NotBuiltYet`, since the builder can only choose among actions that are there. No server.
- The brief is `plan/brief-stage-1.md`: coder, builder, codeanalyzer, security.

### Stage 1 is through (2026-12-30, aaddcabcd)

Two rounds of the coder; codeanalyzer and security passed it. One red of about 12,700 tests, red before the branch too (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`). What each finding became:

| From | Point | Ruled |
|---|---|---|
| coder | `%!user.identity%` a member, read only | yes. It is what 18 and 68 say; the golden's row names them |
| coder | refuse `set %Identity%` | no. It shadows the name in the setter's own app only, and no request can write it once 80 holds |
| coder | SIGTERM | 91 |
| coder | a stat for each goal call | 78 |
| coder, codeanalyzer | an address from a variable | 77 |
| coder | `Port` has no default | stage 2: 443 with a certificate, else 8080, and the step's answer says it |
| coder | `route.remove` takes no method | yes, the whole address goes |
| coder | `response.set` as one action | 90 |
| coder | `delete cookie` | not in this branch |
| codeanalyzer | `Expires` with no cookie; `Signature=%flag%` that is false | gone with 90; refused at run, stage 3 |
| codeanalyzer | small names in `goal/list/this.cs`, `Remove`'s walk, a goal read again goes last | stage 2, with 78 and 79 in the same file |
| builder | no database module, so `LoadUser`'s `select` can't build | a test reads its user from a file |
| builder | `%!user…%` steps | measured again in stage 2 |
| builder | the refusal at `event/on/this.cs` whose example made it bind before every step | stage 2: it names what was asked for |
| builder | event or route for `when a request comes to …` | 92 |
| security | F1 to F4, F6 to F8, F11 and part C | 76, 80 to 86, 88, 89 |
| security | F5, F9, F10 | to settle before stages 3, 7 and 3; in the plan under "Stages" |

The coder's proposal for CLAUDE.md (a module's type leaves common words to the program) stands for docs. Docs also has: `Documentation/v0.2/building_plang_tests.md` and `docs/modules/error.md` name `%!error.StatusCode%`, which isn't there; it is `%!error.status.code%`.

### The tests of stage 2 (2026-12-30, 3ce24280c)

48 of 48 C# rows and 30 of 30 plang tests. Read whole; four things sent back: `statusCode` in 13 tests, `TwoServers` read a variable never set, `is null`, and a row that depends on the machine being quick.

### Stage 2, run 1 is through (2026-12-31, 73fd3294f)

A server starts, answers a GET by running a goal, and stops. Three rounds of the coder; the codeanalyzer and security passed it. This run's 14 plang tests pass. The last full run, the coder's on c8c116565: plang 581 pass, 1 skipped, 16 not built (run 2's); C# 70 red, of which 68 are run 2's stubs, one waits for files (stage 4) and one was red before the branch. I read the module's code and the core's diff, and ran nothing myself.

| From | Point | Ruled |
|---|---|---|
| codeanalyzer v3, 1 | a fourth thing an app is made from (`origin/server.cs`), and `app.Settle` from private to internal | **with Ingi:** both are beyond 68. The architect's suggestion: yes. The first is 91 as built, the second is 86's work `in parallel`. Neither can be seen from plang, and the golden didn't move for them. Nothing is merged before the answer |
| codeanalyzer v3, 2 | a route's own parameters are read at each request, so `add route %page.url%, call Show id=%page.id%` in a loop is a 500 for every visitor | **with Ingi:** what a developer sees. The architect's suggestion: what the address names (`%id%`) and `%!user…%` are read at the request, anything else when the step runs, so one that isn't there is the step's error. Left as it is until then |
| codeanalyzer v3, 3 | `%!user.path.query%` | run 2 |
| codeanalyzer v3, 4 | a page that starts a server | 99 |
| codeanalyzer v3, 5 | `app.WireConsoleChannels` | the backlog |
| codeanalyzer v4, 1 | `on start … in parallel` | 98 |
| codeanalyzer v4, 2 | `action.Start(goal, caller, context)` and `error.IsThrown`, both internal | yes. Neither type is on the locked list; the first takes the place of three copies |
| codeanalyzer v4, 4 | a `before` event on `goal.call` sees the whole goal | the backlog |
| codeanalyzer v5 | the bytes of a root's request | 97 |
| codeanalyzer v5 | a misplaced summary; three members of `type.list` with a context they don't use | run 2; the backlog |
| security | F13, `request.size` has no default | run 2, before the limit |
| security | F14, connections | 101 |
| security | a path's `%user%` against what `before request` writes | run 2: 80 has it already |
| coder | an error nobody threw is a 500 | 102 |
| coder | a machine needs ASP.NET's runtime beside .NET's | yes, the server is built on Kestrel; on the release's checklist in the backlog |
| coder | `os/.data` and `test/.data` don't verify in a container, so nothing builds there | the backlog; building in a throwaway app at the same path works |
| the architect | the flag `_isStopped` on the server | run 2 |

### Stage 2, run 2: the builder's question, and the coder's own choices (2026-12-31, 757e383f5)

The coder's and the builder's parts are through, and no review has run. The coder's gate on d27b8e6e2: C# 3 red in Modules (one waits for stage 4, one was red before, one was red once and green when run again), plang 598 with none red. The plan's own tests, by the builder: 29 of 31, and the two red ones are the question. What is left goes by `plan/brief-stage-2-run-2b.md`: a small coder run, the builder, then both reviews over the whole of run 2. I read the request, the answer, the cookie and the core's diff, and ran nothing myself.

| From | What | Ruled |
|---|---|---|
| builder, 1 | `%failure.id%` isn't readable | 105 |
| builder, 2 | `contains` on a received html page is false | 104 |
| builder | two test goals reworded (`equals 200`; a field that isn't there) | yes, both check the same thing as before |
| builder | `write out file` and a timeout in words, taught | yes |
| coder, 1 | the request item has `path`, `method`, `status` and `duration`; what was sent is read from `%!user%` | yes, one place; the plan says so now |
| coder, 2 | `after request` gets the request's time once more, and runs after a 503 too | yes |
| coder, 3 | an error carries no header or cookie the goal had set | yes. The three safety headers (46) are the server's own, and go with an error too |
| coder, 4 | what is refused before an app is made has no body and no number | yes; stage 5 gives it its page |
| coder, 5 | a body read after the answer has ended is refused | yes |
| coder, 6 | what is read as what; 1024 fields; one packing | yes |
| coder, 7 | the first cookie of a name wins; a header sent several times is one | yes |
| coder, 8 | the first write says the format, to the end | yes |
| coder, 9 | the goal goes on after a redirect | no: 103 |
| the architect | what a header's and a cookie's name may be is one rule written in two places | one place, in this run |

**Why 103** (by reading, not run): the answer takes a body with a 302. With `before request to /admin/**, call Guard` and a `Guard` that says `redirect to "/login"`, the page's goal runs and its page goes out as the body of the 302. A browser doesn't show it, anything else does, and what the goal does (a delete, an order) is done.

### Stage 2 is through (2026-12-31, c531c9d79)

Run 2 passed the codeanalyzer (v9) and security (v3) after four coder rounds, 02:43Z to 06:17Z. The coder's last full run, on 9f97602dd: C# 2 red (one waits for files, one was red before the branch), plang 598 pass and 1 skipped. The plan's own plang tests: 32 of 32, by the builder. I read the diffs and the reports and ran nothing myself.

| From | Point | Ruled |
|---|---|---|
| codeanalyzer v6 to v8 | a redirect in an event after a step; a failed step hidden by such an event; a query's 500; a body with `charset=utf-7` that skipped `after request` | closed in the run |
| codeanalyzer v6 | a redirect in work started `in parallel` doesn't stop the page's goal | right as it is: 103 is about the goal's own steps, and nothing more can be written |
| codeanalyzer v6 | two places read an action's `parallel` option by its name | one internal member on the action; `action` isn't on the locked list. Stage 4's coder |
| codeanalyzer v6 | the value could say which format it goes out in; `Cut(app)` could stand beside `app.Settle` | left: both would add to the locked core, and nothing is wrong with them today |
| codeanalyzer v8 | json with `1e999999` | the backlog |
| coder v8 | a `[Default]` in a setting inside a setting is never given, and nothing says so | the backlog |
| security, F15 | `cancel it` with a step after it, or in a loop, cancels nothing and the page runs | **with Ingi** (asked 2026-12-31): do the steps after it run? Either way the cancel must hold. It is every event's, so it is built when Ingi has answered, before anything is merged |
| security, F16, F17, F18 | a pattern with `%id%`; an `.xml` template; a rendered `.svg` | 107, 108, 109: the first thing in stage 4 |

### Stage 4 is through (2026-12-31, f73799fa1)

06:27Z to 08:33Z. The codeanalyzer passed it at v13 and security at v5, after four rounds of the coder. The coder's last full run, on 0e0b9a8b1: C# 1 red (`ATeachingFileThatCantBeRead_…`, red before the branch), plang 639 pass, 1 skipped, none red. The plan's own plang tests: 39 of 39, by the builder. I read the code and the reports, and ran nothing myself. Nothing here was run on Windows or macOS: what holds there is by reading.

| From | Point | Ruled |
|---|---|---|
| coder | its own choices in v11 | all stand; 115 is one of them |
| builder | `cache 1 year`; a `.data` folder in a test | 116; the C# test has it |
| codeanalyzer v10 | a goal with a `:` in its name was sent; the time; two kinds of file; a file made ready in two places | closed in the run |
| security, F19 | on Windows and macOS another spelling of a name passed a file's guard | closed: a file is sent only by its name as the disk has it, in any case |
| codeanalyzer v12 | the first fix for F19 was too strict and too slow | closed in the run |
| security, F20 | a guard that only says `set response status 403` still has the film sent, and a page's goal the same | **with Ingi** (asked 2026-12-31, with F15). My suggestion: a `before request` that ends with a status of 400 or more ends the request |
| security, F21; codeanalyzer v13 | a folder is listed at a request for a file with no plain letter in its name, and for every file on Windows and macOS | the backlog: what would end it is a member on the disk, in the locked core |
| codeanalyzer v11, v13 | `answer.Cut` on an ended answer; two `Send`s on a request; a waiting question passed on as a yes; an index called `at` | stage 6's coder, first |
| codeanalyzer v10 | the channel asks what kind a value is; two places say what is characters | the backlog: both need the locked core |
| codeanalyzer v10 | a root app's birth +111 KB and its request +114 KB, from the merge of runtime2 | not this branch's. By `encryption`'s own log (26, 41 and its last reviews) about 80 of it is that branch's modules and types, and 35 KB a list that grows a step when a class more is read. Read, not measured again |
| codeanalyzer v11 | what the stage itself costs | 8 KB at a root's birth, inside the band; nothing on a request; held memory flat after 15,000 files |

### Stage 6 is through (2026-12-31, 3741d1fd5)

08:44Z to 10:12Z. The codeanalyzer passed it at v15 and security at v6, after two rounds of the coder. The coder's last full run, on 5c23a0868: C# 1 red (`ATeachingFileThatCantBeRead_…`, red before the branch), plang 689 pass, 1 skipped, none red. The plan's own plang tests: 43 of 43, by the builder. I read the certificate, the name, the origin and the reports, and ran nothing myself. Nothing was run on Windows or macOS.

| From | Point | Ruled |
|---|---|---|
| coder | its own choices in v15 (403 after 404 and 405 and before 401; an OPTIONS from another website is a 405; a key with a password is refused; a renewal asks the permission module first) | all stand |
| coder | no `Host`, two, or a broken one over HTTP/1.1 is Kestrel's 400, not our 421 | stands: nothing runs and nothing is sent |
| coder | the private `Apply` of settings lets an option refuse a value | stands: behaviour, inside the locked core. No member is new |
| coder | https on `localhost` says 30 days of https | 132 |
| coder | a refused post from another website is a line on the `error` channel each time | stands: so is each 500, and the app points the channel where it wants |
| codeanalyzer v14 | `%server%` couldn't be written once it had a plain port; an IPv6 server behind a proxy; two readings of an address; four small ones | closed in the run |
| codeanalyzer v15 | an IPv6 server's name in `ToString`; an array in `IsKept`; one line twice in `proxy` and `origin` | stage 7's coder, first |
| security, F14 | connections | closed |
| security, F22 | one machine can take all the connections | 133 |
| security, F23, F24 | a key sent by a second server; a backup of a key | 135, 134 |
| security | a named proxy must set both headers itself, never pass on what the visitor wrote | the docs, when the branch gets them |
| codeanalyzer | the merge of runtime2: +129 KB at a root's birth | the database module's own (db-stage1 189, 195) |

### What encryption gives (merged into runtime2 at d5846d1e7)

- Its decision 60 closes security's F1.
- Its decision 63: a contract whose name begins with `plang ` is the runtime's own, never an app's. It is built here in stage 3, where a step names one. `contracts` is `contract` there.
- **The size of an `ask`'s callback** (54, 55, 57): a small order closed with the app's own key and saved is about 1.6 kB, about 550 bytes of it the outer signature; the limit is 2 kB. Closing the whole callback once, with no signature of its own outside, saves those 550. It changes 52's words, so it is Ingi's, before stage 7. A closed value has no end of its own and can come twice, so the callback says both itself. It is opened by asking, never by itself.

### To go through, one at a time (listed for Ingi 2026-12-30)

1. The request: 18, 19, 20, 43, 45.
2. Routes: done (22, 23, 24).
3. The answer: 25 to 28, 44.
4. Errors: 29.
5. The caller: 18, 21, 24, 30 to 32. A login is the app's own, a row in its table.
6. The certificate: 33, 34.
7. Limits: 35.
8. Other sites and proxies: 36, 37, 46.
9. Static files: 38.
10. Running: 39 to 42.
11. What a goal writes while it runs, and the open connection: 47 to 51. `ask`: 52 to 57.

### Parked

Two servers on one port, told apart by host: with the websites in the backlog (17).
