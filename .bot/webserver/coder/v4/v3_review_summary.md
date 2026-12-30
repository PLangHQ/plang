# The review of v3 (codeanalyzer, `v3/report.md`, on `cb3df2a4b`): fail

1. `on start call X size=%size%` never got its value: the parameters were read in the server's app, where the step's variables aren't. Running a goal call a step holds, in another context, was written three times.
2. An address with U+FFFE was a 500, not a 400.
3. `write out %!user.path%` sent json.
4. `stop webserver` in the `on start` goal did nothing, and the server opened.
5. The answer's channel was in the core's `channel/`, not in the module.
6. A root birth was 51 KB heavier and a root request 68 KB, with no reason given.
7. to 11. `request.App` was read only by tests; the server asked an error what it is by two names; a route took CLR primitives; role names (`Made`, `_server`, `_from`, `read`); `IsEndless`, a stray helper about a number.

Untested: a page that stops its own server, a server named by its host, `WebserverStopped`.
