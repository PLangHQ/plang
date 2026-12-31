# For the builder: stage 2, run 2

`response.set`, `response.redirect` and the new `response.cookie` run, and so do the two request events. `route.static` and `webserver.require` still answer `NotBuiltYet`.

## New action: `response.cookie`

| Option | Said as |
|---|---|
| `Name`, `Value` | `set cookie "theme" to "dark"` |
| `Expires` | `expires in 30 days`; left out, until the browser is closed |
| `Site` | `lax` (when left out), `strict`, `none` |
| `Readable` | the page's own script may read it |
| `Http` | sent over http too, on a server that answers https |

`Cookie` and `Expires` are gone from `response.set`, which has `Status` and `Header`. I wrote the teaching (`os/system/modules/response/cookie.*.md`, `set.*.md`) and pinned the decider's list again. **None of it has been measured live:** that is yours, three times each, as the brief lists them.

## The events, in formal

```plang
- before request, call LoadUser
/ on.event(Event=%!webserver.request.on.start%, When=before, Action=goal.call(Name="LoadUser"))
- before request to /order/**, call Guard
/ on.event(Event=%!webserver.request["/order/**"].on.start%, When=before, Action=goal.call(Name="Guard"))
```

`after request` is the same with `When=after`. The C# tests run exactly these. There, `%!event!item%` is the request: `.path`, `.method`, `.status`, `.duration`.

## New to read in a step

| Words | Reads |
|---|---|
| `%!user.data%`, `%!user.data.name%` | what was sent: a form's fields, what the json is, a text, or bytes; the query when there is no body |
| `%!user.path.query.from%` | what stands after the `?`; empty when it wasn't sent |
| `%!user.cookie.theme%`, `%!user.header["User-Agent"]%` | what the browser sends along; empty when it wasn't sent |
| `%!user.ip%`, `.ip4`, `.ip6` | where they call from; `.proxy` is empty until stage 6 |

## To build

The 16 plang tests with no `.pr`, and `module/route/add/ANumberInThePath` again (it deletes its file when done, so its `.pr` is out of date).

## Refused, with a message

- `on start call X in parallel` (`OnStartParallel`).
- A status, header, cookie or redirect after the first `write out` (`AnswerStarted`), or outside a request (`NoRequest`).
- An event pattern that covers no address, as `order/**` or one with `..` (`PatternRefused`).
