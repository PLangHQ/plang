# codeanalyzer v15: webserver stage 6, second round

Judged 4d6042f7e8 (code: 5c23a0868). **Verdict: PASS. Next: security.** Nothing for the builder (v7 read).

## v14's findings

| # | Pattern | State |
|---|---|---|
| 1 | a value always writes itself: `%server%` with a plain port | closed: `type/http`, a plang value of the module's; written to json, plang and output in `AServerWithBothPorts_IsWritten` |
| 2 | the value answers: a version 6 host behind a proxy | closed: `host.ToString()` has the brackets |
| 3 | one concept, one birth method: two readings of an address | closed: `type/address`, used by `proxy`, `ip` and its comparison |
| 4 | one question, one answer: the asked name read twice | closed: `message.Authority` |
| 5 | a birth fact: `IsSecure` | closed: settled beside `_ip`; `response/cookie.cs` reads it after |
| 6 | creative names | closed |
| 7 | an array for each file request | closed |

No new smell that blocks in the new code. No member added on the locked core. The golden moves `%server.http%` from
`clr` to `webserver.http` (decision 120).

## Small, for the next stage's coder

1. `type/webserver/this.cs`, `ToString()` and `IsNamed`: `$"{Host}:{port}"` uses the text, so a version 6 server reads
   `::1:8080` and is named that way, while `Name` now says `[::1]`. Older than v16 (read from the code, not run).
2. `type/route/static/file/this.cs`, `IsKept`: `part[Math.Max(part.LastIndexOf('.'), 0)..].ToLowerInvariant() is …`
   takes longer to read than the list with `EndsWith` did. v14 asked only for the array not to be made per request; a
   `static readonly` one does that.
3. `type/proxy/this.cs` and `type/origin/this.cs`, `Create`: the same "one text or a list's rows" line twice.

## Break to see a test fail (announced, reverted)

| Row | Broken | Red |
|---|---|---|
| 81 | `IsKey` not asked for a static file | `TheServersKey_IsNeverSent`, 4 |
| 83 | the 308 goes to the asked name | `PlainPortTests`, 11 |
| 89 | no 421 | `ServerNameTests`, 9 |
| 90 | a local server takes any name | `ServerNameTests`, 9 |
| 92 | every connector is a proxy | `ProxyTests`, 3 |
| 93 | `X-Forwarded-For` read from the start | `ProxyTests`, 2 |
| 98 | no 403 for another website | `OriginTests`, 8 |

## Bench (planghost, i5-11300H, 8 cpus; `birth request`; load 2.9)

| | v14 merge (460e1f79a) | v14 stage 6 (54298e8e9) | now (4d6042f7e) |
|---|---|---|---|
| Sub app birth | 0.05 ms, 35 KB | 0.05 ms, 35 KB | 0.06 ms, 35 KB |
| Root birth | 10.72 ms, 2343 KB | 11.45 ms, 2387 KB | 11.51 ms, 2397 KB |
| Sub request | 0.68 ms, 180 KB | 0.68 ms, 178 KB | 0.68 ms, 180 KB |
| Root request | 16.80 ms, 3496 KB | 16.79 ms, 3541 KB | 16.67 ms, 3532 KB |

Against v14 stage 6 everything is within the band (root birth +10 KB, `webserver.http`). Stage 6 as a whole stays over
it, +54 KB of root birth against the merge; the backlog has the line ("Every module's types are born with every root
app"). Held memory is flat (1.7, 2.2, 2.2, 2.2), and `HeldMemory_DoesntGrowWithTheConnections` passes over https.

## For the architect (the coder's notes, not mine to decide)

- Three of row 89's cases (no `Host`, two, a broken one) are a 400 from Kestrel over HTTP/1.1, not a 421.
- An https server on `localhost` says HSTS, so a browser then wants https from all of localhost for 30 days.

## Tests run

`./dev.sh build`. PlainPort, Origin, Proxy, ServerName, Certificate, Connection, SafetyHeader, StaticRoute, StartStop,
NeverSent, AllowList, EveryType: 0 failed. `plang --test --test.list=plan/webserver`: 43 of 43, 0 stale. No full run
(the coder's gate on `5c23a0868` stands). No mutation left in the source.
