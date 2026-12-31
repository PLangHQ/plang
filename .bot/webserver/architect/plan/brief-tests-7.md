# For the test designer: stage 7 of webserver, long running

Stage 6 is through (3741d1fd5): a server can stand on the internet. This stage lets it stay up: its `on start` goal is taken again when it changes, it counts what it answers, and only so many requests run at once. Branch `webserver`. Stages 3 and 5 come later.

**Read first:** `start.md` beside this file: "While it runs", "Limits and trust" and "What must hold". The decisions: 35, 39 to 42, 60, 78, 95 and 132 to 144 in `../summary.md`, and there "How 39 is met", "How 41 is met" and "How 42 is met". The rows go on from `brief-tests-6.md`, and so do the ways of testing.

## Write

**1. The plang tests:** two of the three rows under `LongRunning` in `test/plan/webserver/start.goal`, `metric/CountsAndTimes` and `setting/APageSeesIt`, and one more with its comment in the index, `module/webserver/setting/Concurrent`: with one at a time and no waiting, a second request that comes while the first runs is a 503. The `.pr` files are the builder's.

`on/cache/TwoRequestsOneRun` waits for Ingi. Leave its row in the index with a comment that says so.

**2. The C# tests:** the table. Where a row holds several cases, they are one test with arguments.

| # | What | Must |
|---|---|---|
| **The setup goal again** | | |
| 109 | the `on start` goal is built anew while the server runs: a route more, a route less, another goal for a route, another `before request`, a setting taken out | all of it holds from one request on, within a second or two. The event runs once for a request, not twice, and the setting is what it was before anybody set it |
| 110 | a goal that the `on start` goal calls is built anew; one that only a page's goal calls | the setup runs again; it doesn't, and the page's next request has the new goal |
| 111 | the new one throws; its `.pr` doesn't read; its `.pr` is gone; then it is put right | the old one answers, and the `error` channel says why once for each change; then the new one is taken |
| 112 | many requests at once while it changes | the setup runs once. No request gets a 404 for a route that is in both, and none gets the new route without the new `before request`. None waits for the setup |
| 113 | a request that runs while it changes | it ends with the events and settings it began with, `after request` too |
| 114 | what the old setup started `in parallel` and still runs, once the last of its requests has ended | is stopped, and the new setup's runs |
| 115 | a route added on the running server, by the app and by a page's goal; at an address the setup has too; a setup's route removed on the running server | stays; is the one that answers; is back |
| 116 | `on start call X size=%size%`, and `%size%` is another by then | the setup is given what it was given at the start |
| 117 | the new setup says another `http.port`, another `connection.concurrent`; the same as before | the `error` channel says that it takes a restart, and the server goes on; nothing is said |
| 118 | the new setup stops the server | the server stops |
| 119 | held memory after 200 changes, against after 20 | doesn't grow |
| **The numbers** | | |
| 120 | ten requests with known times | `count`, `error`, `p50`, `p90`, `p95`, `p99` within a quarter of the true one, `max` exact, all in ms |
| 121 | a goal's 200, 302, 404, 401, 500 and 503 | each counts; only the last two are an `error` |
| 122 | files; an address with no route; a redirect to the one address | not in the server's numbers. A static route has its own; what no route answers is counted nowhere |
| 123 | `%!webserver.route["/product/%id%"].metric.hour.count%`, asked as `/product/5` and as `/product/6`; `["/order"]` with a GET and a POST route; `["POST /order"]`; an address that has no route | 2; the GET's; the POST's; nothing, said as for any missing member |
| 124 | an hour and a minute later; a day and an hour later (a clock the test moves) | gone from `hour` and still in `day`; gone from both |
| 125 | nothing has been asked yet | `count` is 0, and `p50` and `max` are empty |
| 126 | the setup runs again | the numbers go on, for a route that is in both |
| 127 | what 10,000 routes hold: none asked; each asked once | nothing for the numbers; less than 1 KB for each |
| 128 | 10,000 requests from many threads | `count` is exact |
| **How many at once** | | |
| 129 | `request.concurrent` 2, and three that run long; then one ends | two run; the third runs then, and those that wait go in the order they came |
| 130 | the same, and nobody ends within `request.wait` | 503 with `Retry-After: 1`, no goal runs, no app is made, and it is an `error` in the numbers |
| 131 | all turns taken: a file with no event on it; an address with no route; a page of another website that posts | each is answered at once |
| 132 | all turns taken by films with a guard, sent to slow visitors | a page is answered: a file holds a turn while its guard runs, not while it's sent |
| 133 | a visitor who leaves while they wait; a server that stops while some wait | their goal never runs; those who wait get a 503 |
| 134 | the goal throws; its time is up; it has work `in parallel` that still runs | the turn is given back; given back when it is cut; when the work has ended |
| **From stage 6** | | |
| 135 | https on `localhost`, on `127.0.0.1` | no `Strict-Transport-Security` |
| 136 | `privkey.pem.bak`, `key.pem~`, `Start.goal.old`, `Start.goal.bak~`, `a.pr.tmp` under `/**`; `notes.bak` | 404; sent |
| 137 | a second server of the same app, under `/**`: the first one's key, called `tls.txt` | 404 |
| 138 | a visitor who connects and says nothing, on each port; one that keeps the connection after its answer, on the plain port | closed: the setting for it is 30 s, so look that it is set, and don't wait for it; closed with the answer |

**Ruled after the tests were written** (145 to 150), from what the test designer found. The coder writes these, red first:

| # | What | Must |
|---|---|---|
| 139 | one turn, taken; a request waits for it to a page with a guard; the new setup has neither the page nor the guard | the guard runs before the page, or neither does |
| 140 | two run, `request.concurrent` 2; a new setup says 1, and another says 3 | with 1: the next waits until both have ended; with 3: a third runs at once |
| 141 | all but one turn taken; a visitor sends its body a byte at a time; another asks for a page | the page is answered. The slow one, when its time is up: 408, no goal, no app |
| 142 | a route with `max 1 mb` is sent 100 kb; is sent 10 kb | the goal reads all of it, both times, the same bytes |
| 143 | the setup changes, and what is asked then is a file; an address with no route yet | the setup runs again; the next request there is answered by the new route |
| 144 | a 401 with no signature, a 403 for another website's page, a 405, a 413; a goal that throws 401 | not counted; counted |
| 145 | a route put in the place of another; one removed and added again | the numbers go on; they start over |
| 146 | a file sent to a slow visitor | its time in the numbers is until it began to go out |

## Leave

The load test (the coder's, in `Tools/Bench`), what a shared `cache for 10 min` is kept under (Ingi's), pages for the refusals, signatures, http/2.

## Good to know

- Rows 109 to 119 build a goal between two requests: write the new `.pr` whole, as `BetweenRequestsTests` does. No test calls the builder.
- No test waits for a time to pass, but for something that happens, with an end to it.
- Row 120: a goal can't take a known time exactly. Hand the numbers the times themselves, and have one test over http that sees they are fed.
- A row that can't be tested as it's written, or two that collide: tell me, and go on with the others.
- Look for what I've missed. Row 112 is the one where a gap would let somebody past a guard.

## When it's done

Commit, push, and send `ph-architect-webserver` the hash, how many rows have a test, and which don't. About an hour. If it looks like much more, tell me what takes the time.
