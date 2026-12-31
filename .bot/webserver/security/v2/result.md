# webserver security, stage 2 run 1

**PASS.** Judged `039bfebb4`. No critical or high. Two new lows, both for run 2.

## Your own points from stage 1

| | As built |
|---|---|
| F2, names in the path | Held. `Identity`, `identity`, `MyIdentity`, `!user`, `a.b`, `a[0]` are refused. `user`, `Now`, `GUID` are accepted: the developer chooses the name, so harmless now. For run 2: a value's `%user%` must not stand over what `before request` writes |
| F3, nobody is nobody | Held. `%Identity%` and `%!user.identity%` are empty in User and System goals; a sub app asks its origin (`CallerTests`, and by reading) |
| F6, a gone `.pr` | Held: refused, no next goal in its place (by reading `goal/list/this.cs`; `LoaderAsksTests`). The pattern half (`/admin/**`) is run 2 |
| F7, unsigned POST | Held: 401 before an app is made |

## Sent as raw lines

- `/ADMIN`, `//admin/`, `/x/../admin`, `/x/%2e%2e/admin` are `/admin`, by design. `%00`, `%5C`, overlong UTF-8,
  absolute form, `#` are 400. `/admin.`, `/admin;x`, a fullwidth slash, a goal's name, `/system/...`, `/.build/...` are
  404. `get`, `OPTIONS`, `TRACE`, `CONNECT` are 405. No goal was reached that the route list doesn't show.
- A value of `%MyIdentity%` or `%!app%` sent in the path comes out as those characters, also inside a text and after a
  `set`.
- A number segment can't be made large: the request line bounds the digits, and an exponent goes to double, where
  infinity is refused.

## Settings a request reads

- A sensitive setting set by `on start` (made-up key) shows `****`; the whole `llm.setting` object leaves the key out.
- A page's own `set %!webserver.setting...%` is not seen by the next request.
- `write out %!app.actor["system"].identity%` shows name and public key, no private key.
- A page reading outside the root is a 500; nothing of it, nor a question, reaches the visitor.

## What a stranger can make it hold

| Sent | Closed after |
|---|---|
| nothing | 131 s |
| unfinished headers, half a line, a header every 3 s | 31 s (408) |
| a 40 kB header | at once (431) |
| a POST whose body never comes | answered, closed after 7 s |
| 2,000 heads of 30 kB, unfinished | 138 MB held; a GET meanwhile is answered |

## New

**F13 (low): `request.size` has no default.** `%!webserver.setting.request.size%` is empty, typed too:
`set.Request.Size` is null. `[Default("16 kb")]` is not applied to a setting nested in another; `timeout` and `wait` are
C# initializers and are there. Nothing reads the size in run 1. Run 2's limit would read null: an error on every body,
or no limit, depending on how it is written. Fix before the limit is built, with a test that reads the default with
nothing set. The cause is in `type/item/setting/this.cs` (`Fill`) or in how the nested member is born; not traced
further.

**F14 (low): connections are not limited.** `code/Kestrel.cs` sets no `Limits.MaxConcurrentConnections`, so idle ones
(131 s each) add up to the process's file limit, which the app's files and store share. Proposed: a limit in the
server's settings, set in `Kestrel.cs`. A module's setting, no locked core.

## For run 2's list, already in the plan

No time limit on a goal yet, and a visitor who leaves doesn't cancel it (F8). Stage 1's F1, F4, F5, F9 to F12 are not
reachable yet.

## Not run

The full sweep (the coder's gate stands). Semgrep: 28 findings, the same count as stage 1; I didn't compare them one by
one against the touched files.
