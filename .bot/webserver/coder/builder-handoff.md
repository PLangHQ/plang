# For the builder: three new modules

No action does anything yet: each answers `NotBuiltYet`, 501. The teaching is in `os/system/modules/{webserver,route,response}/`.

| Action | Options | Words |
|---|---|---|
| `webserver.start` → webserver | Host, Port, Certificate, Key, OnStart (action) | `start webserver, host plang.is, port 443, certificate "…", key "…", on start call ConfigureWebserver, write to %plang%` |
| `webserver.stop` | Webserver | `stop webserver %plang%`, `stop webserver plang.is` |
| `webserver.require` | Signature | `require signature` |
| `route.add` | Path, Goal (action), Method, Size, Timeout, Unsigned, Webserver | `add route "/product/%id%(number)", POST, max 20 mb, timeout 5 min, no signature, call /product/Show to %plang%` |
| `route.static` | Path (list), Cache, Webserver | `add static route "/robots.txt", "/css/**", cache 30 days` |
| `route.remove` | Path, Webserver | `remove route "/summer" from %plang%` |
| `response.set` | Status, Header, Cookie, Expires | `set response status 201`, `set response header "X" to "y"`, `set cookie "theme" to "dark", expires in 30 days` |
| `response.redirect` | Url | `redirect to "/login"` |

**Wrong in the one build I did, to be taught:**

1. `before request to /order/**, /admin/**, require signature` → came as `webserver.require(Path=…)`. It should be an `on.event` for each path, its action `goal.call(Name="/system/webserver/RequireSignature")`. The goal ships and works.
2. `set layout "/ui/layout.html"` → came as `%!webserver.setting.layout%`, should be `%!ui.setting.layout%`.
3. `set user as developer` → refused, `%user% isn't in the step`. There is no `%!user%` yet.

**Look at:** `after request` came as `When="after"` on `%!webserver.request.on.start%`, as the brief's table has it; is after a request's start the end of the request? A value left out after a refusal goes unsaid: the writer is told "Leave it out if the step does not name it", which is how `to webserver plang.is` was lost.

**To check:** `%id%(number)` stays in `Path` as written, with no `variable` list on the row.
