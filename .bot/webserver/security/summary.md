# webserver, security

**Version:** v2, stage 2 run 1. **PASS** on `039bfebb4`.

**What this is.** Plang can answer on the web: a server starts, answers a GET by running a goal, and stops.

**What was done.** Read the server, address, origin, settings and goal-list code. Probed a live server with raw sockets
through a throwaway C# test (removed). No goal is reachable outside the route list, a visitor's `%name%` stays text,
nobody is nobody, secrets written by a page are `****`. Details in `v2/result.md`; findings in
`../security-report.json`.

**Open, for run 2**

- F13: `request.size` reads null, its `[Default("16 kb")]` is not applied. Fix before the size limit is built.
- F14: no limit on concurrent connections.
- F6's pattern half (`/admin/**` against `/admin`) and F8 (time and size per request).

```plang
- write out %!webserver.setting.request.size%   / empty; should be 16 kB
```

**Next:** run 2 (architect's brief), then security again.
