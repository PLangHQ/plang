# Stage 2, run 2: what comes in and what goes out

The brief: `../../architect/plan/brief-stage-2-run-2.md`. Nothing here needs a new member on the locked core.

**The patterns it stands on:** a birth fact (the request is born with what came in), the first asker loads it (body, headers, cookies), one door (every head and every byte of an answer goes through `type/answer`), a type per kind.

## Shape

| Where | What |
|---|---|
| `type/message` (new) | what came in as the code provider has it: method, target, headers, address, body. Kestrel's is one; a test's another |
| `type/request` | becomes an item: `path`, `method`, `status`, `duration`. Its `start` is the event's moment. What was sent is the user's (`%!user.data%`, `.header%`, `.cookie%`, `.ip%`), said in one place, so the request doesn't carry it too |
| `type/request/pattern` (new) | the requests of one server whose path a pattern covers; `%!webserver.request%` is the one of all |
| `type/request/part` (new) | a part of a request read when it is first asked for, once |
| `type/request/body` (new) | a stream that counts and stops at the size; used around the raw bytes and around what they unpack to |
| `type/request/field/list` (new) | names and values as they were sent; a name sent twice holds a list |
| `type/ip` (new) | `%!user.ip%` |
| `type/answer` | holds the head (status, headers) until the first write, and refuses it after |
| `response.set`, `.cookie` (new), `.redirect` | three steps over the answer's one door |

## Decisions of mine

- **Time.** The request's deadline is pushed on its user's context, and its tasks are cancelled when it is up. `after request` runs after a 503 too, with as long again: else a request that was stopped could never be saved.
- **Headers are copied as the request comes, and the body is closed when the answer ends.** Kestrel uses both objects again for the connection's next request, so a late read could be of another visitor's.
- **An error answers as itself:** no header or cookie the goal had set goes with it.
- **A name not sent** is empty in a query, a form, a cookie or a header (they are `dict<text>`). Json is what the json is.

## Tests

The 68 stubs, and one each for: `request.size` with nothing set, `on start … in parallel`, a page that starts a server, a visitor who leaves, `%user%` in an address, a query's name not sent, a late read of the body.
