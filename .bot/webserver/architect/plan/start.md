# webserver

A web server is a module in plang 2. An app starts one with a step, says which addresses it answers and which goal each one runs, and changes that while it runs.

**Status, 2026-12-31:** stages 1, 2, 4 and 6 are through (3741d1fd5): a server answers with goals and files, on the internet, and knows nobody yet. Stage 7 is next. The decisions, with Ingi's words, are in `.bot/webserver/architect/summary.md`; a number in parentheses here is one of them. The briefs are in `.bot/webserver/architect/plan/`. This plan is kept there too; `test/plan/webserver/start.md` is a copy the coder makes at the start of each run.

## Why

plang 2 can call a website and can't be one. v0.1 can, and what was learned there is worth keeping (its limits, its numbers, its way of streaming), but its server is set once at the start: a new address, a new certificate or a changed limit needs a restart, and it serves every file of a type it knows, whether the app meant to or not.

Ingi, 2026-12-29: "we need to probably have a lot more configurations than we have on 0.1. But what we have there is, you know, certificates, routing, all kinds of stuff", and "Of course, we need to follow the OBP pattern. That's very important."

What it opens for: plang.js, the open connection and `ask` on the web stand on this server, each on a branch of its own.

## What is in this branch, and what comes after

| Branch | What | Decisions |
|---|---|---|
| **webserver** (this one) | the server, addresses, who is asking, files, pages, https, limits, numbers | 1 to 13, 17 to 25, 27 to 47, 58 to 61, 63 to 65, 67, 75 to 102 |
| **signatures over the bytes as sent** | small, from runtime2 after `encryption`; stage 3 here stands on it | 71 |
| **plang.js** | the browser's side, reworked whole; other signing algorithms; `navigate to`; a write to one element; the small page that signs and asks again; the server serves the script and puts its line in each full page | 26 (its `redirect` is here), 62, 66, 72, 73 |
| **the open connection** | write to one identity, to everyone, to everyone on a page; `subscribe to website` | 48 to 51, 74 |
| **`ask` on the web** | the callback, `keep`, `on callback`; after the encryption branch | 52 to 57 |

Until plang.js is there, a browser that opens a page needing a signature gets a 401, like anybody else (62), and an `ask` in a page's goal is refused with an error that says it isn't there yet. It never hands out a snapshot.

## What the developer sees

```plang
Start
- set error channel as SaveError
- start webserver, host plang.is, port 443, certificate "//etc/letsencrypt/live/plang.is/fullchain.pem", key "//etc/letsencrypt/live/plang.is/privkey.pem", on start call ConfigureWebserver, write to %plang%

ConfigureWebserver
- set layout "/ui/layout.html"
- set %!webserver.setting.request.size% = 16 kb
- add route "/", call /home/Home
- add route "/product/%id%(number)", call /product/Show
- add route "/order/create", POST, call /order/Create
- add route "/photo", POST, max 20 mb, call /photo/Save
- add route "/report", timeout 5 min, call /report/Make
- add route "/webhook/github", POST, no signature, call /webhook/Github
- add static route "/robots.txt", "/css/**"
- add static route "/img/**", cache 30 days
- before request, call LoadUser
- before request to /order/**, /admin/**, require signature
- before request to /video/**, call CheckAccess
- after request, call SaveRequest

LoadUser
- select * from users where identity=%!user.identity%, return 1 row, write to %user%
```

The words are Ingi's or were shown to them. All of them build, three of three, measured live in stage 1 (`.bot/webserver/builder/v1/result.md`), but for those that read or set `%!user…%`, which isn't there before stage 2, and `LoadUser`'s `select`, which needs the database module. A test's `LoadUser` reads its user from a file until then.

### Starting and stopping

| | What happens |
|---|---|
| `start webserver, port 8080, on start call ConfigureWebserver` | the goal runs first, then the port opens (5, 6). The app stays up until the server stops |
| the `on start` goal fails, or stops the server | the server doesn't start, and the step gives that error |
| `on start call ConfigureWebserver in parallel` | refused: the goal is done before the port opens (98) |
| no `port` | 443 with a certificate, else 8080 |
| `port 0` | a port that is free, and `%plang.port%` says which (93) |
| the port is taken | the step gives the error, naming the port |
| `start webserver` twice, another host or port | two servers in one app, each with its own routes, events and settings (3) |
| `add route "/summer", call /page/Summer to %plang%` | added while it runs (4); the same path and method again replaces it |
| `add route …` in a page's goal | goes to the server the request came to (60) |
| `add route …` where no server calls and none is named | refused; it never picks one |
| `remove route "/summer" from %plang%` | the address is a 404 from then on |
| `stop webserver %plang%`, Ctrl+C, or the service is stopped | nothing new is taken, what runs gets up to 30 s to finish, what runs after an answer too (95) |

### Addresses

| | What happens |
|---|---|
| `/product/5` with `"/product/%id%(number)"` | the goal gets `%id%`, a number |
| `/product/abc` | 404, the goal doesn't run (22) |
| `/product/new` beside `/product/%id%` | the exact one wins, in whatever order they were added (23) |
| `/Product/5/` | the same as `/product/5` |
| `/order/create` asked with GET | 405 |
| anything without a route | 404 |
| `add route %page.url%, call /page/Show` | the address is what the variable holds, so routes can come from a table (77). An address begins with `/`; a `%name%` inside one is the request's, and a variable that holds no address is refused |
| `add route "/u/%Identity%"`, `"/u/%!user.x%"`, `"/u/%user.id%"` | refused: a value in the path has a plain name of its own (80) |

### What the goal knows about the request

| | |
|---|---|
| `%!user.data%` | what they sent: the fields of a form, the json, or the query when there's no body (18, 19) |
| `%!user.path%`, `.query.page`, `.url` | the address (45) |
| `%!user.identity%`, `%Identity%` | who signed; nothing when nobody did (18, 64) |
| `%!user.ip%`, `.ip4`, `.ip6`, `.proxy` | where from (37) |
| `%!user.cookie.theme%`, `%!user.header["User-Agent"]%` | what the browser sends along (43) |
| `%!user.developer%` | false, until `set user as developer` (30, 31) |

### What the goal answers

| | What happens |
|---|---|
| `write out %page%` | goes to the browser at once (47): html as html, a dict or a list as json, a text as text |
| the same, opened in a browser, with a layout set | the layout with the part in it (25, 63) |
| asked for in plang's own format | a signed Data (27) |
| `write out file "terms.pdf"` | the file, with its own type (28) |
| `set response status 201`, `set response header "X" to "y"`, `set cookie "theme" to "dark", expires in 30 days` | (44); after the first `write out` they are refused, since the answer has left |
| `redirect to "/login"` | a 302, and the request's goal ends there: no step after it runs, and in a `before request` the page's goal never starts (103) |
| `throw "The basket is empty", status 400` | the visitor sees that message (29) |
| any other error | the visitor sees a nice page with a number, and the whole error is on the `error` channel under the same number, which is the error's own `id`, `%error.id%` in plang (94, 105) |
| `after request, call SaveRequest` | the goal reads `%!event!item.path%`, `.status` and `.duration%`, as an event's item is read today (94) |
| the same for a developer | the whole error, on the page |

### Signatures

| | What happens |
|---|---|
| a POST with no signature | 401, the goal doesn't run (24) |
| the same on a route with `no signature` | the goal runs (61) |
| a GET under `/order/**` with `require signature` | 401 unsigned, the page when signed (21) |
| a signed request sent a second time, or to another address, method or website than it was signed for | 401 |

### Files

| | What happens |
|---|---|
| a file with no route | 404, whatever its type (12) |
| `"/img/**"` | the files under it, with their types; `*` stops at the folder (58) |
| a route, and no such file under it; a folder | 404; no other route is asked (111) |
| a goal, a `.pr`, a file or a folder that begins with a dot, a link to one of them | never served, also under a route; `/.well-known/` is the one exception, and needs its own route (59, 112) |
| asked for again, unchanged | 304, no content (38) |
| `cache 30 days` | the browser doesn't ask for 30 days |
| part of a film | that part (206), also when a goal writes the film out (113) |
| a text file, by a browser that takes it packed | sent packed (38, 114) |
| `before request to /video/**, call CheckAccess` | runs before the file is sent, and can refuse it (9). A file with no such event runs nothing (8) |
| `before request to /product/%id%, call CheckAccess` | runs for every `/product/…`, as the route `/product/%id%` answers them (107) |

### While it runs

| | What happens |
|---|---|
| a goal file changes | the new one runs within a second, also when another goal calls it (39, 78) |
| `ConfigureWebserver` changes, or a goal it calls | it runs again, and its new routes, events and settings take over in one go, with nobody waiting for it (138). If it fails, the old ones stay and the error is on the `error` channel |
| a request that runs just then, or waits for its turn | ends with the route, events and settings that were there when it came (145) |
| a file or a table that `ConfigureWebserver` reads changes | nothing by itself: the app adds the route to the running server (149) |
| a route was added on the running server | it stays, and holds at its address over the setup's (139) |
| the change is to the ports or to `connection.concurrent` | the `error` channel says that it takes a restart (140) |
| `%plang.metric.hour.p95%`, `%!webserver.route["/search"].metric.day.count%` | `count`, `error` (a status of 500 or more), `p50`, `p90`, `p95`, `p99` and `max` in ms, for the last hour and the last 24 hours (41, 42). The server's are its goals'; each static route has its own (143) |

### On the internet

| | What happens |
|---|---|
| `certificate` and `key` on the start step | https. A file that isn't there, isn't allowed, doesn't read, or a key that doesn't fit: the step fails, naming the file (118) |
| the certificate has run out, or is for another name | the server starts, and the `error` channel says it (118) |
| the certificate's file changes | the next visitor gets the new one, within a second. One that can't be used leaves the old one in place, and the `error` channel says why (33, 119) |
| the file is a link, as certbot's are | each renewal is another file, so the permission has to cover the folder they lie in: `/etc/letsencrypt/archive/plang.is/**` (119) |
| `http://plang.is/x?y=1`, `https://www.plang.is/x?y=1` | 308 to `https://plang.is/x?y=1`. No goal, event or file is asked (34, 121) |
| port 80 is taken | the server runs, and the `error` channel says it (120) |
| asked by another name than its `host` | 421 (122). With no `host`, `localhost` and this machine's own numbers are its names |
| the browser's safety headers | on every answer; https at once for 30 days only over https (46, 125) |
| a page of another website posts here | 403, unless the app has named that website (124). Its own pages may, behind a proxy too (129) |

### Limits and trust (35, 36)

| Setting, `%!webserver.setting.…%` | From the start | Over it |
|---|---|---|
| `request.size` | 16 kb | 413, cut off as soon as it's over |
| `request.timeout` | 30 s | the goal is stopped, 503. What the visitor sends is within it: whoever is too slow gets a 408, and no goal runs (147). A visitor who leaves doesn't stop it (100) |
| `request.concurrent` | the load test says | waits for its turn. A file takes none while it is sent (141) |
| `request.wait` | 2 s | 503, and no goal runs |
| `stop.wait` | 30 s | the rest is stopped |
| `connection.concurrent` | 10,000 | the connection is closed. Both ports count together. Read as the port opens (101, 126, 131) |
| `http.port` | 80 when the server's port is 443, else none | the plain port, that only sends to https (120) |
| `proxy` | none | the proxies whose word is taken for the caller's address, and for https: an address, a network (`10.0.0.0/8`), or a list (123) |
| `origin` | none | the websites whose pages may call this one, each by its whole address (`https://app.plang.is`) (124) |

## How it works

### Who is who

```
the app that starts it                 lives as long as the server
└─ the server        %plang%           its port, certificate, routes, numbers
   └─ the server's app                 ConfigureWebserver runs here: its events and settings
      └─ a request's app               one for each request a goal answers; User is the caller
```

- **The server's app is new since the talk** (the architect's). The `on start` goal needs somewhere to run that is the server's own. An event is held on the actor that bound it, so in the starting app two servers would share each other's `before request`. With an app of its own, each server has its events and settings, a request's app takes them in as any sub app does (`actor/this.cs`, `origin.@event`), and a reload is a new such app that takes the old one's place, with nothing to take off one by one. It is a sub app over the same folder, so it uses the same goals, and costs about 0.15 ms once.
- **What it means for the developer:** `ConfigureWebserver` doesn't see the variables `Start` has set. It can't: it runs again long after `Start` is done. What it needs is given: `on start call ConfigureWebserver size=%size%`.
- **A static file makes no app** (8), unless an event names its path.
- **What must outlive a request is kept in the starting app:** which signatures have been used, and what `cache for 10 min` keeps. Today every app has its own cache (`app/this.cs`, `_cache`), so in a request's app a signature could be used again and a cached step would never be found.

### The parts (`app/module/webserver/`, all new)

| | What it is, and what it answers |
|---|---|
| `type/webserver` | the server: `route`, `metric`, `setting`; opens, stops, reloads |
| `type/route`, `route/goal`, `route/static`, `route/list` | an address and what answers it. The two kinds answer for themselves; the list only picks one, and adds and removes |
| `type/request`, `request/pattern` | what came in and what goes out: `path`, `method`, `status`, `duration`. What was sent is read from `%!user%`, in an event too. `before request` is its `start` moment (`%!webserver.request.on.start%`), and `before request to /order/**` is the start of a pattern of them (`%!webserver.request["/order/**"].on.start%`), as `before each goal in /api/*` is of a pattern of goals (`goal/pattern/this.cs`). A pattern covers the folder it names too: `/order/**` is `/order` and all under it, whatever the case (85) |
| `type/path` | `%!user.path%`, made once from what came in |
| `type/ip` | `%!user.ip%` |
| `type/metric` | counts in slots; answers its percentages |
| `type/certificate` | the file and its key, read again when it has changed |
| `channel` | the request's `output`: a message channel (`channel/type/message/this.cs`) over the answer |
| `code/Kestrel.cs` | the only file that knows ASP.NET, behind `[Code]` as `http`'s is |
| actions | `webserver.start`, `.stop`, `.require`; `route.add`, `.static`, `.remove`; `response.set` (status and headers), `.cookie` (90), `.redirect`. They are three modules under `app/module/`, there since stage 1, each answering `NotBuiltYet` |
| `route/type/address` | an address as the step writes it, there since stage 1 |

`set layout` is a setting, so no action. `set user as developer` is an ordinary set of `%!user.developer%`.

### One request, from start to end

1. Kestrel hands over the request. Its address is made into one `path`: case, a slash at the end, `%2F`, `//` and `..` are settled here, once. **The route, the event and the file all ask that same path.** An address that can't be made into one is a 400.
2. The server picks the route. None: 404. A static one with no event on its path: the file goes out, done.
3. A turn is waited for, then the size is judged.
4. A signature, when there is one, is checked in the starting app. A bad one is a 401, and no app is made. None, on anything but a GET or a HEAD whose route doesn't say `no signature`: a 401, from the first stage that takes a request (84).
5. The request's app is made. Its User is the caller, its `output` is the answer, and `%!webserver%` in it is the server.
6. The values in the path are set. Then the events before it run, so what an event writes wins (80). Then the goal. Each `write out` goes at once.
7. An error is shown by the page for its status.
8. The answer ends. The events after it run, the request is counted, the app goes.

### What a signed request is

Ingi's rule since June holds: what goes as `application/plang` is signed at the border. A signed request is a Data in plang's own format whose signature says, in a contract of its own, **the method and the whole address, with its host**: `plang request POST https://plang.is/order/create` (76).

| The request | Where the signed Data is |
|---|---|
| has a body in plang's format | it is the body, and it is `%!user.data%` |
| has no body (a GET) | in the header `X-Signature`, and it holds nothing |
| has another body (a photo) | in `X-Signature`, its value the hash of the body and its content type |

- **Only that contract makes it a request.** Without it, it's a signed value like any other, and a 401. What a server answers never has it, so an answer sent back isn't its own request.
- **Why not in `properties`,** as this plan first said: they are plain data and go along when a value is passed on. Security ran it: a stranger's value with a method and an address in its properties went out again signed with the receiver's own key. A server that only repeats what it was sent would then give away requests in its own name (`.bot/webserver/security/v1/result.md`, F1).
- **`sign` refuses a contract that begins with `plang`,** so no step writes one by hand. `encryption` does the same with `plang encryption`; the two are one rule when both are in.
- **The address is compared as the server's one `path` makes it** (scheme, host, port, path, query), so a host in capitals or a port that goes without saying is the same address.
- **One request, one signer.** The caller is who signed the outermost layer, never somebody whose signed value lies inside. A body in plang's format and an `X-Signature` on the same request is a 400 (82).
- **Headers and cookies aren't signed,** so who signed vouches for neither. The docs say so.
- **It covers the bytes as they were sent** (71), which a branch of its own brings before stage 3.
- **The host is new, and it closes a hole.** `read https://…` signs the method, path and body today, and not the host (`type/item/path/http/this.cs`, `Sign`; its comment says the receiver checks the host, but the host isn't there to check). A website that gets such a request could send it on to another plang website, and be taken for the one who signed. Nothing checks these signatures yet, so nothing has gone wrong. Both ways out are changed to the form above: `read` and `save` of a url, and `http.request` with a body in plang's format, which names no address today.
- **The server knows its own name** from its `host`. Left out, the server answers this machine only (localhost), and takes signatures for that name only. The name is never taken from the request's `Host` header, which the sender writes.
- **Checked by what is there:** `type/item/wire/kind/plang/this.cs` (`Decode`) checks the signer, the time and that it's used once. New is what it was signed for, and how long it may last.
- **A request's signature lasts 5 minutes, whatever it says itself.** One made later than now (a small difference between clocks aside) is refused, and so is one that names an end further off. Today a signature dated 2099 is good until then (the backlog, "A signature made in the future is taken"), and the server would have to remember each of those as used until 2099.
- **No setting turns the check off.** `signing` has one that ignores a second use (`nonce = ignore`); a request's check never reads it.
- **What is used is remembered in memory,** so within those 5 minutes a request is good again after the process has started anew. A reload keeps it, since it's the starting app's. Whoever would use it has to have caught the request inside https. The docs say so (89).

## The locked core

Ingi's yes, 2026-12-30 (68). Each is what something already decided needs; the surface golden is re-pinned with that number. Anything more comes to the architect first.

| New | What for |
|---|---|
| `%!user%`, a shortcut (`os/system/shortcut/user.goal`) | 18 |
| a user's identity can be the one who signed (`actor/role/user.cs` answers none for everybody today). `identity` is a member of the actor and can't be written: as a property any goal could change who is asking (stage 1, doubt 4) | 18, 64 |
| `%Identity%` is the caller's in a goal run as System, and empty when nobody signed: never the app's own (81) | 64 |
| `developer` on the actor, false by default, true under `--debug` | 31 |
| a third thing an app can be made from, inside the code: a request, beside the code and an actor (`app/origin/`). It answers who the user is, where the output goes, how long the app lives and which cache it uses | 18, 47, 35 |
| a setting a sub app hasn't got is its maker's | Ingi's rule from `windows`: "if sub app ask for setting and is unset, then get it from parent". Today a page wouldn't see `set %!llm.setting.model% = …` made at the start |

`data`, `ip`, `cookie`, `header` and `path` need nothing new: the server adds them as properties, which an actor takes already (`property.IOwner`).

A fix inside the core, with nothing new: a goal that another goal calls is read again when its file has changed (`goal/list/this.cs`, `Find`). Done in stage 1.

## What stage 1 showed

Each was run (`.bot/webserver/coder/v1/result.md`).

| | | What it settles |
|---|---|---|
| 1 | `%user%`, set by an event's goal, is there in the goal that runs after, two apps down too | as planned |
| 2 | a called goal stayed old | fixed. Each call now asks the disk, 19 µs and 7 KB, in every plang app and for every row of a `foreach`. **It asks at most once a second for each goal** (78), so a loop of 1,000 asks once. A goal whose `.goal` is there and whose `.pr` is gone is one that isn't built, and is refused: the next goal of its name never runs in its place (79) |
| 3 | `%!webserver%` is the server where there is one, else the module | the server puts itself on each request's app, and its `setting` answers the module's settings (an override of `item.Setting`) |
| 4 | a program can write over a property on the user, never a member | `identity` is a member. `data`, `ip`, `cookie`, `header` and `path` stay properties |
| 5 | `%id%(number)` was read as the program's variable | `route.address`, a type of the module's own. An address that is one variable whole is that variable's value (77) |
| 6 | the app stays up; what runs is cut at once when a request's app lives by the actor that started the server | **the server is one of the starting actor's tasks,** which `Settle` waits for already, and `stop webserver` and Ctrl+C both reach it as its cancel. A request's app takes its life from the server. The service being stopped (SIGTERM) kills plang at once today, and is taken as Ctrl+C is (`PlangConsole/Program.cs`), in stage 2 |
| 7 | an event runs `/system/webserver/RequireSignature`, and an error there stops the page | as planned |

## Stages

Each ends with its tests green and a review, security's too, before the next one starts. This is the heavier way: everything here is what comes from outside, and the later branches stand on it.

| | Stage | The developer gets |
|---|---|---|
| 1 | **Words and doubts.** Through, aaddcabcd | nothing yet |
| 2 | **A server that answers.** Start, stop, `on start`, routes, `%!user.data%`, `.path`, `.header`, `.cookie`, `.ip`, `write out`, status, header, cookie, redirect, the two events, the limits, a plain error answer. Nobody is known yet: `%!user.identity%` and `%Identity%` are empty, and a POST needs `no signature` on its route | a json API for what needs no caller |
| 3 | **Who is asking.** What a signed request is, both ways; `%!user.identity%`, `require signature`, `developer`. After `encryption` and the signature branch (71) | an API that knows its callers |
| 4 | **Files.** Static routes, types, 304, parts, `cache`, compressing, an event on a file | css, images, film |
| 5 | **Pages.** The layout, `before page load` (75), the error pages (Ingi sees the design first) | a website |
| 6 | **On the internet.** The certificate, port 80, `www.`, the safety headers, `proxy`, `origin`, a limit on connections (101) | https |
| 7 | **Long running.** The setup goal again when it changes, the numbers, how many at once, the load test, which sets `request.concurrent`. The shared cache has a run of its own (157) | a server that stays up |
| 8 | **How far up a step ends** (153, 154), the web file types (155), and the upload's share of the turns (163) | `cancel it` that cancels |

Stages 2, 4, 6 and 7 are through (c531c9d79, f73799fa1, 3741d1fd5, 31d5ef2a20). **8 is next, then 5** (158 to 161, its tests' brief is `plan/brief-tests-5.md`). Stage 3 waits for the signature branch. The shared cache comes after 8.

**To settle before its stage:**

- **3, with Ingi: `--debug` on a server with a name.** `developer` is true under `--debug` (31), so a server plang.is run with it would show every visitor the whole error (security, F10).
- **3: the types a visitor's body may name.** Security ran it: a signed body that says `path` arrives as a live path, and a step that reads it reads the server's own file. The web takes text, number, bool, datetime, list, dict and binary, at every depth, and the rest is a 400. What another plang app may send stays with `from-outside`, where Ingi hasn't decided.
- **3: a server behind a proxy.** A request is signed for `https://plang.is`, and the server itself answers `http://plang.is:8080`. What the named proxy says (123) has to be in the address it compares with.
- **5 is settled** (158 to 161): the error pages, and each page's goal says its own data source.
- **The shared cache, with Ingi: what `cache for 10 min` is kept under when many visitors share it.** Not in stage 7's run. By reading (`goal/step/action/this.Fingerprint.cs`): the key holds the actor's name, which is `User` for everybody, and what the step itself is given, never what a goal it calls reads. So `call ShowProduct, cache for 10 min` would show product 5 to whoever asks for 6, and one visitor's page to another (security, F9).

## What must hold

- **One path.** `/order//5`, `/ORDER/5`, `/order%2F5` and `/x/../order/5` never pass a `before request to /order/**` that `/order/5` doesn't.
- **A file is asked for as a path in plang,** so the gate judges it and a link out of the app isn't followed for a visitor. A question to a person is never asked for a request: it's a refusal.
- **Nothing of one request is seen by another.** What `cache for 10 min` keeps is to be shared, once it's settled what it is kept under (above). Until then a request's app keeps its own, and nothing is shared.
- **A caller can't make the server remember more and more:** numbers are kept by route, never by what was asked; used signatures go when they are too old, and a nonce longer than 64 characters is refused.
- **Nobody is nobody.** With no signature `%!user.identity%` and `%Identity%` are empty, in a system goal too, and never the app's own (81).
- **Nothing in an address can name what is plang's:** a value in the path has one plain name, with no `!`, dot or index, and not `Identity` or `MyIdentity` (80).
- **A guard covers what it looks like it covers:** `before request to /admin/**` holds for `/admin`, `/admin/` and `/ADMIN/x` (85).
- **The time and the size are of the whole request** (86). The 30 seconds hold reading the body, checking the signature, the goal and what it started `in parallel`. The size is counted as it comes in, and again as it unpacks when the body is compressed. Kestrel's own limits on the headers hold for `X-Signature`.
- **A cookie is safe unless the step says otherwise** (88): not readable by a script, sent over https only when the server has it, and not sent along from another website's form.
- **A `require` that requires nothing refuses,** also when what it requires is a variable that is false.
- **A key is never sent,** though it may lie in the app's folder under a route that says `/**`: not the server's own, and no `.pem`, `.key`, `.pfx` or `.p12` (127).
- **Where a visitor is sent is never theirs to say:** the server's own `host` is in it, never the request's.
- **What a header says of who is asking** (`X-Forwarded-For`, `X-Forwarded-Proto`) is believed only from a proxy the app named.
- **An error to a visitor** never names a goal, a file, a step or a setting, and `GoalNotAllowed` never says the name that was sent.
- **Cost.** A request that a goal answers costs what the bench's request app does, and a static file makes no app. Held memory doesn't grow with the number of requests.

## Goes away

- In `type/item/path/http/this.cs`: the signed line of method, path and body as text, and the comment that the receiver checks the host.
- In `http/request.cs`: "The request itself is not signed", once a body in plang's format names its address.
- In `channel/type/message/this.cs`: "Web extends Message (when shipped)" becomes what is true. Its `ask` keeps taking a snapshot until the `ask` branch; the web's refuses.
- From v0.1 nothing is copied: no static metric class, no list of known file types, no `default` server that is picked when none is named.

## The patterns (`Documentation/v0.2/obp-patterns.md`)

| Pattern | Here |
|---|---|
| a type per kind, decided at birth | a goal's route and a static one are two classes; no flag, no switch |
| one question, one answer, on the element | a route says whether it fits a path and what it needs; the pattern of requests says which it covers; a route counts itself |
| a birth fact, not a search | a request is born with its path, settled |
| the first asker loads it | the body is read by who asks first (the signature, else `%!user.data%`); cookies, headers and `ip` when a goal reads them; the certificate by the step that starts the server, and again by a visitor after its file has changed |
| one door | every answer leaves through the request's channel, every address becomes a path in one place |
| a compound name is a dot path | `request.size`, `metric.hour.p95`, `user.ip.proxy` |
| an event is on the actor | `before request` is held by the server's app and taken in by each request's |

## Tests

`start.goal` beside this is the index: one plang test, in words, for each thing under "What the developer sees". A test starts a server on a free port on this machine, calls it with plang's own `http` steps and `read https://…`, and stops it; two apps in two folders are two callers. In C#: every way to write the same address, the size cut off while it comes, a signature for another host, method or address, one used twice, the certificate changing, two servers in one app, a reload that fails halfway, what an error tells.

The edges and refusals of each stage are a table in its brief for the test designer (`brief-tests-2.md` for stage 2), written before the stage is built.

## Not in this branch

In the backlog: many websites under one root (17), a certificate from Let's Encrypt (33), a new process taking over the port without a gap (39), `clean` (65). Left out: a limit for each caller (35).
