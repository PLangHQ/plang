# webserver stage 7, security: PASS

No critical or high. One new medium for the architect, three lows. Nothing for the coder or the builder. The builder's
v8 changes no teaching, and I found nothing in it for security.

## The brief's questions

**Past a guard between two setups?** Not within a request. It takes one setup as it arrives, and its route, events,
settings and app are that one's, through the wait for a turn. Routes added on the running server are shared by all
setups, as ruled (139). One window is left, between requests: F28.

**What can a visitor make the server hold?**

| What | How much |
|---|---|
| Those who wait | one per connection, at most 2 s each, up to 16 kb read ahead: about 160 MB at 10,000 |
| Turns, slow sender, route at the default size | none: read before the turn |
| Turns, slow sender, route with a larger `max` | all of them: **F25** |
| Turns, slow reader | all of them, if a page is large enough: **F26** |
| Numbers | fixed slots per route; a visitor adds no entry |
| Setups | a visitor starts none: only a changed goal does |

**How large must a page be (F26)?** On this machine's loopback, with a 4 KB receive window that is never read: 30 KB,
100 KB, 300 KB and 1 MB were taken at once; 3 MB and 8 MB held the turn until `request.timeout`. `tcp_wmem` here goes
to 4 MB. Over a real network it was not measured. How bad: for an app with such a page, 16 connections every 30 s stop
all pages. Low for most apps, whose pages are far smaller.

**Who reads the numbers?** Only the app's own code. `metric` and `route` are not `[Out]` on the server, so writing the
server out doesn't send them, and no address leads to them. A visitor learns from a 503 that the server is full, no
more. A visitor can skew them: F27.

**F22, F23, F24: closed as ruled.**

- F22, probed: silent 31 s, half a head 408 at 31 s, after an answer 31 s. A body never sent to an address that takes
  none is dropped after 6 s. The https handshake was not probed. One machine can still open many (35).
- F23: the key is asked of every listening server of the app.
- F24: backup endings are taken off first. `key.pem.bak1` or `.backup` are still sent: not in the ruled list.

## F25 (medium): a slow upload holds a turn

```
concurrent 1; route POST /upload, unsigned, max 1 mb
headers, Content-Length 500000, then 17,000 bytes and nothing
GET /small  ->  503, until request.timeout (8 s in the probe, 30 s by default)
```

Decision 147 says what is past `request.size` is read with the turn, and its aim is that no turn is held for a visitor
who sends slowly. For an upload route that aim isn't met. Until stage 3 every POST route is unsigned. Kestrel's minimum
body rate is off (`code/Kestrel.cs:52`). Choices: a minimum rate while a body is read under a turn (I'd take this); give
the turn back while waiting for bytes; cap the turns that arriving bodies may hold.

## Also seen, not findings

Both by reading.

- A file with only `after request` bound gives its turn back as it goes out and then waits for one with no limit of
  time. A burst can leave many apps waiting after their connections are gone. New requests queue behind them, so it
  doesn't keep growing.
- A setup goal that never ends stops every later renewal until a restart: it has no time limit.

## Tests run

`SetupAgainTests` 27, `ConcurrentTests` 19, `MetricTests` 36, `InternetRulingTests` 15: 0 red. Semgrep: no hit in the
`webserver` or `route` modules. I did not run `./dev.sh full` or `plang --test`; the coder's and codeanalyzer's stand.

F15 and F20 still wait for Ingi.
