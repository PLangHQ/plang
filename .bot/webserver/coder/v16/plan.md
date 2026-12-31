# v16: the codeanalyzer's seven findings on stage 6

| Finding | Pattern | What is done |
|---|---|---|
| 1 | the value answers | `type/http`: `%server.http%` is a plang value of the module's, with the port. The listener stays the provider's and is tagged no more |
| 2 | the value answers | `host.ToString()` has the brackets a number of version 6 has in an address |
| 3 | one concept, one birth method | `type/address` reads a written address, for `proxy` and `ip` both |
| 4 | one question, one answer | `message.Authority` is what is asked for; `Host` and the website's judging read it |
| 5 | a birth fact | `IsSecure` is settled with `_ip` |
| 6 | names | `_context`, `_stat`, `Stat`, `characters`, `origin`, `End(status)` |
| 7 | | the array goes |

Tests: a server with both ports written (`output.write`, json, plang, `%server.http%` alone); a version 6 host behind a
proxy; a proxy written mapped, one with a port refused. Each seen red under a mutation.

The surface golden moves with decision 120 (`%server.http%`): `clr` becomes `webserver.http`, with its port. Nothing in the
locked core changes.
