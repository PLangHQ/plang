# Review of v15 (codeanalyzer v14, FAIL on 1)

1. **Blocking.** `%server%` can't be written once it has a plain port: `%server.http%` was the provider's own listener.
2. A server at a version 6 number, behind a named proxy, refuses its own pages (403).
3. A written address is read two ways, so a proxy written `::ffff:127.0.0.1` is taken and never believed.
4. The asked name is read twice.
5. `request.IsSecure` is worked out at each ask.
6. Creative names in `certificate` and `origin`; `Refuse(204)` refuses nothing.
7. `route/static/file._kept` is a new array for each file request.

Bench: stage 6 is +44 KB of a root app's birth; it wants a decision or a backlog line.
