# For the test designer: stage 2 of webserver, a server that answers

Stage 1 is through: the actions are there and each answers `NotBuiltYet`. No server is built, so each test is red before the code. Branch `webserver`.

**Read first:** `test/plan/webserver/start.md`, whole; "Stages" says what stage 2 is. The decisions are in `../summary.md`, and its table "Replaced decisions" says what no longer holds. The words the builder gets right are in `.bot/webserver/builder/v1/result.md`.

## Write

**1. The plang tests:** every row under `Answers` in `test/plan/webserver/start.goal`, each at the path the index says, in words as a developer writes them. The `.pr` files are the builder's and are never written by hand. The index changes with it:

- `APostIsSigned` moves from `Asking` to `Answers` as two rows: a POST on a route without `no signature` is a 401 and its goal doesn't run; the same with `no signature` runs. The third, a signed one, stays in `Asking`.
- New under `Answers`: `module/route/add/FromAVariable`, where `add route %address%, call …` answers at the address the variable holds (77).
- `LoadUser` reads its user from a file, since there is no database module yet.
- Each POST in these tests goes to a route with `no signature`.

A test starts its server on a free port on this machine, calls it with plang's own `http` steps, and stops it. If a free port can't be had in plang's words, tell me.

**2. The C# tests:** the table below. Where a row holds several cases, they are one test with arguments.

| # | What | Must |
|---|---|---|
| **Addresses** | | |
| 1 | `/order//5`, `/ORDER/5`, `/order/5/`, `/order%2F5`, `/x/../order/5`, `/order/%35`, each with `before request to /order/**` | the event runs, or it's a 400. Never the goal without the event |
| 2 | `/%00`, `/%zz`, `/..`, `/a\b` | 400, no app made |
| 3 | `before request to /order/**` | runs for `/order`, `/order/` and `/ORDER/x`; not for `/orders` |
| 4 | `/product/new`, `/product/%id%(number)` and `/product/%name%`, added in every order | `new` the first, `5` the second, `abc` the third |
| 5 | the same address and method added again; the same address, another method | replaces it; both are there |
| 6 | `%Identity%`, `%MyIdentity%`, `%!user%`, `%!x%`, `%a.b%`, `%a[0]%`, one name twice | `add route` refuses, naming the value |
| 7 | an address from a variable: one that holds `/one`, one never set, one that holds `one`; in a static route's list `["/a", %extra%]` | `/one`; the step's own missing variable; refused, it must begin with `/`; both addresses |
| 8 | `%id%(number)`: `5`, `-5`, `5.5`, a number too long for any; `%name%`: `caf%C3%A9` | a number, or a 404; `café` |
| 9 | routes added and removed while 100 requests run | each request is answered by the routes before or after, never an error |
| **Starting and stopping** | | |
| 10 | no `host` | it listens on this machine's own address only |
| 11 | no `port` | 443 with a certificate, else 8080 |
| 12 | the `on start` goal fails | the port was never open, and no server is left to be named |
| 13 | another `Host` header than the server's | `%!user.path.url%` never holds it |
| 14 | `stop`, with a request of one second running | that one is answered whole, a new one isn't taken |
| 15 | the same with a request longer than `stop.wait` | cut when the wait is over, and `stop` ends |
| 16 | Ctrl+C and SIGTERM to a running plang with a request in it | the request is answered, then the process ends in order |
| 17 | the starting goal has ended | the app stays up until the server stops |
| 18 | two servers in one app | routes, events and settings of one are never the other's |
| **What comes in** | | |
| 19 | a `Content-Length` over the limit; a body with none that goes over while it comes; one that unpacks (gzip) to over it; one of exactly 16 kb | 413 before it's read; 413 when it's over; 413; taken |
| 20 | `max 20 mb` on a route, and `max 1 kb` | the route's own, larger or smaller than the setting |
| 21 | a body that comes too slowly; a goal that runs too long; work it started `in parallel` | each counts in the 30 seconds: 503, or cut when something has been written |
| 22 | a form, a form with a file, json, plain bytes, no body | `%!user.data%`: dict, dict with the file as its bytes, what the json is, binary, empty |
| 23 | json that doesn't read; json nested deeper than the reader takes | 400 |
| 24 | a form's fields `a=1&a=2`, `a.b=1`, `!x=1` | a list; the names are names and never a path |
| 25 | PUT, PATCH, DELETE and POST with no `no signature` on the route; the same with something in `X-Signature` | 401, the body not read, no app made. Nothing in the header is taken yet |
| 26 | HEAD on a GET route; OPTIONS | the headers alone; 405 that says which methods there are |
| **Nobody is nobody** | | |
| 27 | `%!user.identity%` and `%Identity%`, in a goal run as User and one run as System | empty. `%MyIdentity%` is the app's |
| 28 | `set %!user.identity% = "x"` | refused, read only |
| 29 | `%!user.data%`, `.cookie`, `.header`, `.ip` of two requests at the same time | each its own |
| **What goes out** | | |
| 30 | a dict, a list, a text, a rendered page, a number, nothing | json, json, text, html, text, a 200 with nothing; utf-8 said |
| 31 | status, header, cookie or redirect after the first `write out` | the step is refused |
| 32 | a line break in a header's name or value, a cookie's name or value, a redirect's address | refused |
| 33 | a cookie; one over https | `HttpOnly`, `SameSite=Lax`; `Secure` as well |
| 34 | a secret written out | `****` |
| 35 | a file outside the app; anything that would ask a person | refused, and nobody is asked. The visitor gets the 500 with its number |
| 36 | `ask` in a page's goal | an error that says it isn't there yet, and no snapshot in the answer |
| **Errors** | | |
| 37 | `throw "…", status 400`, any other error, a missing goal, a step that isn't allowed | the message; for the others a number, and the visitor's answer holds no goal, file, step, setting or message of ours. The `error` channel has all of it under the same number |
| 38 | an error after the first `write out` | the answer ends there, and the channel has the error |
| 39 | an error in a `before request` goal; in an `after request` goal | the page's goal doesn't run; the answer is as it was. Both are on the channel |
| 40 | an `error` channel that fails itself | the server goes on |
| **Between requests** | | |
| 41 | a variable set in one request, read in the next; `%user%` from `LoadUser` | not there |
| 42 | `cache for 10 min` on a page's step, two requests | runs twice, until stage 7 |
| 43 | what is held after 3,000 requests, against after 300 | doesn't grow |
| **In the core** | | |
| 44 | a setting made while it runs, read in a sub app; one the sub app made itself; one written in the sub app | the maker's; its own; the maker's is as it was |
| 45 | `%!webserver%` in a request's app, and `%!webserver.setting.request.size%` there | the server; the setting |
| 46 | one held goal called 1,000 times in a loop; the goal changed, called more than a second later | one ask of the disk; the new goal (78) |
| 47 | a goal whose `.goal` is there and whose `.pr` is gone, with another of its name further on | refused as not built; the other doesn't run (79). It changes `CalledGoalChangedTests` where they say otherwise |
| 48 | an event on something that names none | the refusal names what was asked for, never `%!app.type.step%` |

## Leave

Signatures, files, the layout, https, the numbers and reload: later stages. Row 33's https half may be asked of the cookie itself, with no certificate.

## Good to know

- `[Code]` holds ASP.NET, so most rows can be asked of the server's own types without a port. Rows 9, 10, 14 to 17, 19, 21 and 43 need a real one.
- Row 2 and row 1 need an address no .NET client will send as written: write the request line to a socket.
- A test that waits, waits on something that happens, never on a time it hopes is enough. Rows 21 and 46 set the time small through the setting where there is one.
- A row that can't be tested as it's written, or two that collide: tell me, and go on with the others.

## When it's done

Commit, push, and send `ph-architect-webserver` the hash, how many rows have a test, and which don't.
