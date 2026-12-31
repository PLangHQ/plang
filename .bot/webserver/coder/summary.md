# webserver, coder

**Version:** v18, stage 7: long running, with the codeanalyzer's findings fixed. Details in `v17/result.md` and `v18/result.md`. Earlier stages: files are v11 to v14, the internet v15 and v16, incoming and the answer v3 to v10.

**What this is.** A web server that stays up for weeks. Its setup goal runs again when it changes, with no restart; it counts what it answers; and it runs only so many goals at once, so a rush makes visitors wait in line instead of stopping the server.

```plang
Configure
- set %!webserver.setting.request.concurrent% = 64
- add route "/product/%id%", call Product
- add route "/status", call Status

Status
- write out %!webserver.metric.hour%
- write out %!webserver.route["/product/%id%"].metric.day.p95%
```

## What the codeanalyzer flagged, and what changed (v18)

- **A replaced route was never let go.** The numbers are now its place's, an address and a method, and not found through the route before:

```csharp
// before: before._next = this;      every route replaced was held by the one before it
// now:    Place = before.Place;     both count in one place, and the old route can go
```

- **`route["/order"]` could answer the POST.** It asks the running server's routes and the setup's together now, and takes the GET.
- **A body that broke as it was read ahead** was read as if it were whole. Whoever reads it is told now. The exception isn't let out, as the report says to: then `after request` wouldn't run, and an older test says it must.
- **Small:** the percentiles hold for a request of any length; `named` is `name.list`; `turn.list.Limit` and `connection` take the number.
- **Not settled:** the codeanalyzer measured half my speed for a file, on a loaded machine. I have not measured it again: the machine was loaded now too.

## For the architect to look at first

**`request.concurrent` is 16, and that is low for an app that calls an llm.** The rule in the brief gives 16. But a goal that waits for somebody else takes no cpu, and is held to the same 16:

| `request.concurrent` | page, 256 at a time | a goal that waits 100 ms, 256 at a time |
|---|---|---|
| 16 | 689 a second | **145 a second, p50 1.7 s** |
| 64 | 584 | 562 |
| 256 | 658 | 1,738 |

With 16, the 17th visitor of an app whose pages take an llm 10 seconds gets a 503 after 2. A higher number costs a page little: the three differ by about as much as two runs do. I kept 16 since that is the rule; I would take 64. It is one number, in `setting/request/this.cs`.

**How the 16 was read.** The server's own limit was out of the way (10,000), and 1 to 256 visitors asked over http, on planghost (i5-11300H, 8 cpus), with the asker on the same machine:

| At once | 1 | 4 | 8 | 12 | 16 | 24 | 32 | 64 | 256 |
|---|---|---|---|---|---|---|---|---|---|
| text, a second | 796 | 3,031 | 3,859 | 3,953 | 3,947 | 4,015 | 3,937 | 3,824 | 3,219 |
| page | 382 | 861 | 981 | **1,036** | 884 | 845 | 768 | 757 | 759 |
| post | 516 | 1,153 | 1,279 | 1,157 | **1,415** | 1,245 | 1,376 | 1,307 | 1,015 |
| page, p50 ms | 2.3 | 4.5 | 7.5 | 11.8 | 17.0 | 27.9 | 41.1 | 82.7 | 330 |

A text gives no more past 8 to 12, a page past 12, a post past 16. After that each only takes longer. It is two for each cpu, so another machine has another number.

10,000 open and silent connections hold: 7 kB each over http, 14 kB over https, and a page beside them is answered in 9 and 28 ms.

## How it is built (`PLang/app/module/webserver/type/`)

- `setup`: one run of the `on start` goal and all it made: its app (events, settings), its routes, the goals that ran in it. A request holds the one it came to from birth to end; the last to let go ends it. A new one is made beside it and put in its place in one write.
- `metric`: 72 slots of length for each minute of the last hour and each hour of the last day. A route counts itself, `route/goal` its server too. A route nobody asked holds nothing.
- `route`, `route.list`: plang values now, so `%server.route["/order"]%` can be asked.
- `turn`: the server's turns (`turn.list`), and the one a request holds. `using` gives it back however the request ends.
- `request/body`: reads ahead up to the server's `request.size`, before the turn is waited for.

The whole of a request's life with a turn, in `request/this.cs`:

```csharp
using var time = _time = new time.@this(_timeout, life);
if (await Refused(time.Token) is { } status) { await End(status); return; }   // too slow 408, too much 413
using var turn = _turn = new turn.@this(Webserver.Turn);
if (!await turn.Take(_wait, time.Token)) { await Late(); return; }            // 503, Retry-After: 1
if (_answer.IsGone) { await End(503); return; }
await using var app = Setup.Make(_answer);
```

## What I settled

- **HSTS** (132): a server on this machine never says it, unless the visitor came by https through a proxy the app named.
- **`http.port` "takes a restart"** is said only when the server is https: else the port is never opened.
- **A setup that fails** is tried again when any goal it calls changes, one it never came to included.
- **`route[...]`** is matched as the step wrote it, the type too (`%id%(number)`). The names of the values don't matter.
- **A file guarded by an event** gives its turn back as it goes out. What runs `after request` takes one again and waits as long as it needs.
- **Not counted:** what is refused before a goal runs, a 408, and a visitor who left while waiting. A 503 for want of a turn is counted, as an error.
- **A server that stops** gives those who wait a 503 and says nothing on the `error` channel.
- **An older test changed with 147:** `TheTimeHoldsTheWholeRequest("slow body")` said 503 with the goal begun. It is a 408 now, and no goal runs.
- **A plang test changed:** in `CountsAndTimes.test.goal`, `throw "made to fail"` is now `…, status 500`. A throw that names no status is a 400, which is no error in the numbers.
- **`webserver.type.name.list`** (my own, `named` before) was open to the builder as a type. It is internal now.

## What to know before going on

- **A page loses a quarter when many wait.** 1,030 a second with 16 visitors, 736 with 64, though 16 run in both. A text loses nothing. I don't know why; it is in the backlog.
- **What a visitor can make the server hold:** 16 kb for each connection while it sends or waits, so 160 MB at 10,000. For security.
- Nothing is run on Windows or macOS.

**The gate:** `./dev.sh full` on `c6c2738bfc`. Modules 9666, 1 red (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`,
red in the baseline too). Types 1486, Wire 726, Data 1024, Generator 207, Runtime 1671: 0 red. plang --test 693: 692 pass,
0 fail, 0 stale, 1 skipped.
