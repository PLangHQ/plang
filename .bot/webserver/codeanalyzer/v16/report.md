# codeanalyzer v16: webserver stage 7, long running

**Verdict: FAIL**
**Next bot: coder**

Judged `5878df1170` against `3741d1fd5`. Nothing for the builder.

## The brief's three questions

- **A part of a new setup:** none seen. The new one is put in place by one volatile write and a request holds one from
  its birth. The running server's own routes are shared by every setup, by design. `Turn.Limit` is set just after the
  swap, which does no harm.
- **Who owns the old app:** a count in `setup`. The server's hold is released in `Renew`, and the last request
  disposes the app.
- **Held per request and not given back when it throws:** nothing found. The turn and the time are `using`, the app
  `await using`, the setup a `finally`, `_running` a continuation.

## Findings

### 1. A replaced route is never let go (pattern: one birth method / split lifecycle) — `type/route/this.cs`, `Follow`

`Follow` leaves `before._next` pointing at what took its place, so that `before.Metric` finds the numbers. A setup's
route that the running server has shadowed stays alive, and its `_next` is the first running route. Each re-add at that
address links one more: `setup route → r1 → r2 → … → rN`.

Probe (20 re-adds, then GC): with the address also in the setup, **20 of 20 held**; without it, 1 of 20 (the live one).

This is the use decision 149 describes: routes from a table, added again to the running server when the table changes.
Where the setup added those addresses at the start, every change keeps one route per row, with its goal call, until the
setup runs again. By reading, not run: the next renewal then walks the chain by recursion, under nested locks
(`before._next.Metric`), so a long enough one ends the process.

**Fix at the root:** the numbers belong to the address and method, not to a chain of routes. Hand one holder from the
old route to the new (made empty, its `metric` made at the first count) and both count into it. `_next` and
`lock (_segment)` go with it. It must not cost: rows 127 (nothing for numbers until one is asked; a holder per route is
a few bytes, so say if 127 reads that as something) and 145, and a request of the setup before still counted in the
route's place. It needs a test, red first: the probe above with `WeakReference`.

### 2. `%server.route["/order"]%` answers the POST when the GET is the setup's (pattern 12, one question one answer) — `type/route/list/this.cs`, `Get`

`Get` asks the running list, and the setup's only when that has nothing at the address. With the GET added by
`on start` and a POST added to the running server, `At` finds the POST in the first list and stops. Decision 143 says
the GET's.

Probe: one GET asked, then `route["/order"]…count` was **0**, `route["GET /order"]…count` was 1.

**Fix:** one lookup over both lists, as `At(path, other, context)` does for a request: at one address and method the
running one answers, then the GET is picked among what is left. Row 123 has both methods in the setup, so it needs the
split case.

### 3. A read ahead that breaks loses what it had read — `type/request/this.Data.cs:474`, `type/request/body/this.cs`, `Fill`

The last `catch` in `Refused` swallows any other exception, on the comment that whoever reads the body is told. `Fill`
rewinds `_ahead` only when it ends well, so the reader starts at the end of the buffer and gets the rest of the stream.
Probe with a stream that throws on its second read: sent `bbb ddd eee`, read `dddeee`, no error.

Kestrel's body throws `IOException`, which is answered 400 above, so it takes something unexpected. **Fix:** don't
swallow it (`Start`'s catch answers 500 with a number); if it stays, rewind in `Fill`'s `finally`.

## Small, for the same pass

- `type/metric/stretch/this.cs`: 72 slots end near 6.3 minutes. A route with `timeout 10 min` reports a p95 of about
  340 s for requests that took 600, outside "within a quarter". By calculation.
- `type/metric/this.cs`, `Now`: every `Count` makes a list (`TakeWhile(...).ToList()`) and a closure (`RemoveAll`),
  where the brief says a few additions.
- `type/turn/list/this.cs`, `Limit`: takes an `int`, lowered at both callers. Hand it the `number`.
- `type/named`: named for an adjective (creative name). It is the base of `proxy` and `origin`: a text or a list of
  texts that names some.

## Smells (Pass 1b)

| Smell | |
|---|---|
| second answer, fork | yes: finding 2 |
| split lifecycle | yes: finding 1, the chain through `_next` |
| creative name | yes: `named` |
| glued name, verb+noun, naked collection, middleman, cross-file lock, stored twice, flat copy, raw hand-off, stray helper | no. `Webserver.Add`/`Remove` choose between two lists, they don't pass through |
| broken seal, opened box, clr leak, late stamp, envelope | no, but see `Limit` above |
| eager placement | no |

Locked core: nothing added. The golden's new entries are the module's own types. No nested-`if` form (return early) in
the files read.

## Tests

- `plang --test`, `plan/webserver`: **46 of 46** on `5878df1170`. Read in the `.pr`: `Concurrent` and the asserts of
  `CountsAndTimes` compare what the steps say.
- Mutations, each red and reverted: 112 (two renewals at once allowed), 113 (`after request` taken from the server's
  app now), 132 (the turn kept while a file is sent), 134 (the turn not disposed), 139 (the request's app made from the
  setup there is now), 141 (no read ahead). Swapping only the route pick to the current setup turns nothing red: the
  window between `Take` and the pick is too small to hit.
- I did not run the full sweep: the coder's gate is on `3f8a09a16`.

## Bench (planghost, i5-11300H, 8 cpus)

Birth and request against v15 (`4d6042f7e8`):

| | v15 | now |
|---|---|---|
| Sub birth / sub request | 35 KB / 180 KB | 35 KB / 180 KB |
| Root birth | 11.51 ms, 2397 KB | 11.87 ms, 2445 KB |
| Root request | 16.67 ms, 3532 KB | 17.01 ms, 3591 KB |

Held memory is flat over the rests (sub 2.2 → 2.3 → 2.3 → 2.1 MB). The root app is 48 KB more: by reading, the new
module types (route, route.list, metric, span, turn and so on), the same part decision 136 ruled for stage 6. The
branch's decisions don't cover stage 7's share yet.

**Load test, run twice; neither row is kept in `record.md`,** since other work loaded the machine during both.

- `text`, `page` and `post` over http at 1 and 16 visitors matched the coder's in the second run (727/3485, 408/992,
  477/1053 a second, against 755/3540, 400/1030, 526/1325). The silent connections matched (7 and 16 kB each, a page
  answered beside them).
- `file` over http was about half the coder's in both (2047 and 7608 at 1 and 16, against 4969 and 18650). **Not
  settled.** Since the coder's `e07220018` only `setup/` and `webserver/` changed, neither on a file's path, by reading.
  I began A B A B and stopped it at a load of 55 to 60.

So I neither confirm nor dispute 16 from my own numbers.

## For the architect

- `request.concurrent` 16 against goals that wait (the coder's note) is still open.
- Root birth +48 KB.
