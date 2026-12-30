# coder v3: webserver stage 2, run 1

The brief: `.bot/webserver/architect/plan/brief-stage-2.md`. Only run 1.

## Patterns (`obp-patterns.md`)

- **A type per kind, decided at birth:** a request is an origin (`origin/request.cs`) beside `code` and `actor`; `route/goal` is a route.
- **One question, one answer, on the element:** the origin answers who the caller is, which cache a check uses, where output goes. Nothing asks "is this a request?". A route says whether it fits a path; the server answers its own port.
- **A birth fact, not a search:** a request is born with its path, settled once.
- **One door:** every address becomes a path in `webserver/type/path`; every answer leaves through the request's channel.
- **The first asker loads it:** ASP.NET is touched only when a server starts.

## Order

1. Goal list: the once a second (78), a goal not built is refused (79), the small ones from codeanalyzer v2.
2. `event.on`'s refusal names what was asked for.
3. SIGTERM as Ctrl+C.
4. Settings: what a sub app hasn't got is its maker's.
5. Origin `request`, `identity` on the actor, `%Identity%` the caller's, `%!user%`.
6. The server: path, address, routes, settings, channel, Kestrel behind `[Code]`, `start` / `stop` / `add` / `remove`.
7. The test bodies of the rows green after run 1; the golden with 68; the measurement of a root app's birth; `dev.sh full`.

## Decided here (small)

- `https` (a certificate) is stage 6: a start that names one is refused as `NotBuiltYet`, never served as plain http. The port it would take is still 443, a birth fact of the server.
- A value stands alone between two slashes (`/a/%x%(number)`); one in the middle of a name (`/a-%x%`) is refused.
- `/x/../order/5` is settled to `/order/5`; `..` above the root is a 400.
