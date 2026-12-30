# webserver, stage 2, run 1

The code is `a268af77d`.

## What runs

```
GET /product/5
  code/Kestrel.cs            the only file that knows ASP.NET: hands on the method and the raw target
  type/webserver  Answer     one request, held until all it started has ended
  type/request    Respond    path → route → 400, 404, 405 and Allow, 401; no app is made for any of these
  type/path                  the address, decoded once and settled: the route and %!user.path% ask this one
  type/route/goal            the values the address gives, then the goal call as the step wrote it
  origin/request             the request's app: who asks, where output goes, whose cache checks a signature
  channel                    output is the answer: a dict or list as json, else text; ask is refused
```

- **Life.** The server is a task of the actor that started it. Its app and its requests live by the server's own token, so a Ctrl+C, a SIGTERM or `stop webserver` lets what runs finish for `stop.wait`, then cuts it.
- **Errors.** A thrown error answers with its own status, any other with 500. The answer holds nothing else, and the whole error is on the `error` channel.

## Settled here, to be said no to if wrong

- **An error nobody threw is a 500, not its own status.** The brief says "its status", but a missing goal is a 404 to plang, and `OnlyANumber` in run 2 expects a 500.
- **A certificate is refused as `NotBuiltYet`** (https is stage 6), never served as plain http.
- **A value stands alone between two slashes** (`/a/%x%`, never `/a-%x%`), and is a text, a number, a bool or a datetime. `*`, `?`, `#`, `\` and a lone `%` in an address are refused.
- `/x/../order/5` is `/order/5`; above the root is a 400.
- A route's call parameters are read at each request; those of `on start call` when the server starts.
- `stop webserver` in a page's own goal answers at once: it can't wait for itself.
- With no `host` and `port 0` it listens on 127.0.0.1 only; another port also on `::1`. A host that is a name listens on all the machine's addresses.
- `max` and `timeout` on a route are taken and do nothing yet.
- Removing a route removes every method's at that address.

## For the architect

1. **`AListOfAddresses_TakesOneFromAVariable` is red and stays so until files are served.** Its comment says both addresses answer, and the brief keeps `route.static` at `NotBuiltYet`. I wrote the body as the comment says. What the brief asks of the list is tested by `OutTests.AStaticRoutesList_TakesAVariable`, green.
2. **plang now needs the ASP.NET runtime on the machine**, not only .NET's: `PLang.csproj` has the framework reference the brief asks for, and it is in the console's runtime config.
3. **A connection whose body never comes** is held by Kestrel for some seconds after the 401 is sent. For security.
4. `os/` can't be built as an app here: `SettingSignatureInvalid` on `os/.data`. `user.pr` was built at the same path in a throwaway app and copied unchanged.
5. In the backlog: two apps on one folder that both ask first for the app's identity make one each.

## Tests

- The bodies of run 1's rows are written, on a real port except where a row needs none (`ServerFixture.cs`). New: `OutTests` (what a goal writes, what an error says, 405, the static list), and one in `CalledGoalChangedTests` for a sub app that lives on.
- `LoaderAsksTests` and `SubAppSettingTests` changed: a held goal asks nothing right after a load, as the brief says; and the second read its setting by a path through the variable store, which takes root names only.
- The signal test starts plang with SIGINT's default: a program a script starts in the background ignores it, and the test then waited for ever.
- The first run with the keys went as the instructions say: `MissingLlmKey`, then a saved build.
