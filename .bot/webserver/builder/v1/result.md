# webserver, stage 1 (builder): the words, measured

Live, `cache=skip`, each step built three times in three folders of one throwaway app. **Before** is the coder's teaching, **after** is this commit (`d37b14926`). `ok` means the formal the plan asks for.

## Steps of the brief's table and `start.md`

| Step | Should be | Before | After |
|---|---|---|---|
| `set error channel as SaveError` | `channel.set(error, call SaveError)` | 3 | 3 |
| `start webserver, host …, port 443, certificate …, key …, on start call ConfigureWebserver, write to %plang%` | `webserver.start` + set | 3 | 3 |
| `start webserver, on start call Configure` | `webserver.start(OnStart)` | 3 | 3 |
| `start webserver, port 8080, on start call ConfigureWebserver` | `Port`, `OnStart` | 2 (OnStart dropped) | 3, and 6 of 6 more |
| `… host plang.is, on start call …` | `Host`, `OnStart` | 3 | 3 |
| `… certificate …, key …, on start call …` | `Certificate`, `Key`, `OnStart` | 3 | 3 |
| `start webserver, port 8080, write to %plang%` | `Port` + set | 3 | 3 |
| `… on start call ConfigureWebserver size=%size%` | the call's `Parameter` | 3 | 3 |
| `stop webserver %plang%` / `stop webserver plang.is` | `webserver.stop` | 3 / 3 | 3 / 3 |
| `require signature` | `webserver.require` | 3 | 3 |
| `add route "/", call /home/Home` | `route.add` | 3 | 3 |
| `add route "/product/%id%(number)", …` | path kept, no `variable` list | 3 | 3 |
| `… POST, …` / `… POST, max 20 mb, …` / `… POST, no signature, …` | `Method`, `Size`, `Unsigned` | 3 | 3 |
| `add route "/report", timeout 5 min, …` | `Timeout`, no `on.timeout` | **0** (both) | 3 |
| `add route … to %plang%` / `to webserver plang.is` | `Webserver` | 3 / 3 | 3 / 3 |
| `add route "/upload", POST, max 20 mb, timeout 5 min, no signature, … to %plang%` | all options | 3 | 3 |
| `add static route` one path, two paths, `cache 30 days`, `to %plang%`, `to webserver plang.is` | `route.static` | 3 each | 3 each |
| `remove route "/summer"`, `from %plang%`, `from webserver plang.is` | `route.remove` | 3 each | 3 each |
| `set response status 201` / header / cookie / cookie with `expires in 30 days` | `response.set` | 3 each | 3 each |
| `redirect to "/login"` | `response.redirect` | 3 | 3 |
| `write out %page%` / `write out file "terms.pdf"` / `throw …, status 400` | as today | 3 each | 3 each |
| `before request, call LoadUser` | `on.event` on `%!webserver.request.on.start%` | **0** | 3 |
| `after request, call SaveRequest` | the same, `When="after"` | **0** | 3 |
| `before request to /order/**, require signature` | event, calling `/system/webserver/RequireSignature` | **0** | 3 |
| `before request to /order/**, /admin/**, require signature` | two events | **0** | 3 |
| `before request to /video/**, call CheckAccess` | event on `request["/video/**"]` | **0** | 3 |
| `before request to /order/**, /admin/**, call CheckAccess` | two events | **0** | 3 |
| `set layout "/ui/layout.html"` | set `%!ui.setting.layout%` | **0** | 3 |
| `set %!webserver.setting.request.size% = 16 kb` (also `request.timeout`, `stop.wait`, `proxy`) | `variable.set` | 3 each | 3 each |
| `write out %plang.metric.hour.p95%` / `%!webserver.route["/search"].metric.day.count%` | `output.write` | 3 each | 3 each |
| `set user as developer` | set `%!user.developer%` | **0** | **0**: no `%!user%` yet |
| `%!user.data…%`, `.path`, `.identity`, `.ip`, `.cookie`, `.header` (5 steps) | read as written | **0** | **0**: no `%!user%` yet |
| `select * from users where identity=%!user.identity%, …` | a query + set | **0** | **0**: see below |

## Said another way

| Step | Came as | Before | After |
|---|---|---|---|
| `start a web server on port 8080 and run Configure when it starts` | start with `OnStart` | 3 | 3 |
| `listen for web requests on port 8080, then call Configure to set it up, keep the server in %server%` | start with `OnStart` + set | 2 | **7 of 9** (else a `goal.call` beside the start) |
| `shut down the web server %server%` | stop | 3 | 3 |
| `when someone asks for /about, run /page/About` / `route "/contact" to …` | `route.add` | 3 / 3 | 3 / 3 |
| `serve the files in "/images/**"` / `let browsers cache the files "/css/**" for a week` | `route.static` | 3 / 3 | 3 / 3 |
| `delete the route "/summer"` | `route.remove` | 3 | 3 |
| `accept POST requests at "/upload" up to 10 mb, handled by /file/Save` | `route.add` | 3 | 3 |
| `return status 201` | `response.set` | 2 (else `goal.return`) | 3, and 6 of 6 more |
| `respond with status 404`, header, cookie, `send the visitor on to /login` | response | 3 each | 3 each |
| `the request must be signed` | `webserver.require` | 3 | 3 |
| `when a request comes in, call LoadUser` / `once a request is done, call SaveRequest` | before / after event | **0** | 3 / 3 |
| `when a request comes to /order, require a signature` | event | **0** | 3 |
| `only take signed requests under /admin/**` | event | **0** | **2** |
| `when a request comes to /video/**, call CheckAccess` | before event | **0** | 3 |

## What was wrong in the prompt

- **Nothing in `on.event`'s teaching named a web request.** The writer guessed (`%!webserver.on.request%`, `%!app.type.webserver.on.hit%`).
- **The refusal then taught a wrong answer.** `PLang/app/event/on/this.cs:153` ends every "names no event" with `(Event=%!app.type.step.on.start%, When=before)`. On the retry the writer copied it, so `before request` was built as *before every step*, with no error. This is C#, left as it is.
- **`%!app.module.webserver.request…%`**, which some runs wrote, is the module, not the running server.
- **The decider was certain of `on.timeout`** (0.93) for a route's `timeout 5 min`, so leaving it out was refused and the writer added it.
- **`set layout`** went to `webserver.setting` because the line under it sets one. No teaching named `ui.setting.layout`.

## What changed (`os/system/`)

`modules/on/` (notes, three examples, both descriptions), `modules/variable/set.examples.md` (layout), `modules/webserver/` (module description, start notes), `modules/response/` (module description, one example), `builder/llm/decider.json` (`goal.return` and `on.timeout`, the "no" side). `pick_golden.json` is re-pinned: its diff is these words only.

## For the architect

1. **There is no database module**, so `LoadUser`'s `select …` can't be built whatever is taught (the writer invents `db.query` / `database.query`). The plan's example and any test of it need another step.
2. **`%!user%` doesn't exist**, so `set user as developer` and every `%!user.…%` read are refused. To be measured again when the shortcut is there (stage 3; stage 2 for `.path`, `.data`).
3. **The refusal's fixed example** (above) is worth a coder's fix: name the path asked for, not `%!app.type.step%`.
4. **Stage 2 has to answer what the words now build:** `%!webserver.request.on.start%` and `%!webserver.request["/x/**"].on.start%`, with `When="after"` running when the answer has ended. Until then each builds with an `EventUnreached` warning.
5. **A choice to say no to:** `when a request comes to /video/**, call CheckAccess` now builds as a before-request event, while `when someone asks for /about, run /page/About` builds as a route. Before, the first was a route too.

## The gate

`./dev.sh full` on `d37b14926`:

| Suite | Total | Red |
|---|---|---|
| Modules | 7236 | 1: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the coder's baseline too |
| Types, Wire, Data, Generator, Runtime | 1311, 714, 982, 207, 1680 | 0 |
| plang --test | 567 | 0 (566 pass, 1 skipped, 0 stale) |

The keys: saved in the throwaway app, the first command ending in the expected `MissingLlmKey` and the second building. The app and its `.data` are deleted.
