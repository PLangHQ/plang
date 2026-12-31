# webserver, coder v15: stage 6, on the internet

Commits: `460e1f79a` (runtime2 merged in), `7e378773d` (what stage 4 left), `d7dfd2294` (the stage), `5236b924c` (the surface golden, one more test).

## Three of row 89's cases answer 400, not 421

The comment over `AnotherName_Is421` says 421 for all seven. A request over HTTP/1.1 with no `Host`, with two, or with one that is no name (`plang.test@evil.test`) is answered 400 by Kestrel, before our server is asked, and Kestrel has no option that lets them through. So the test checks:

- over the socket: 421 for the four others, 400 for these three; for all seven no goal runs and no file is sent;
- the server's own answer, with no Kestrel between: 421 for all seven;
- no `Host` over HTTP/1.0, which Kestrel does let through: 421 over the socket too.

Kestrel's own 400s don't carry the safety headers either.

## What was built

| Row | Where | What |
|---|---|---|
| 76 to 81 | `type/certificate` | Reads its two files through their paths. The step is the first to ask; after that a visitor who connects has it asked, at most once a second. The new one is used when it and its key fit, else the old one stays and the `error` channel says why, once for a change. Made once for each certificate |
| 81, 127 | `type/route/static/file` | `.pem .key .pfx .p12` in any case are never sent, nor the server's own key whatever it is called, by where it lies |
| 82 to 88 | `type/request` `Respond`, `type/webserver` `Open` | The plain port and `www.` are answered before a route is looked for and before an app is made |
| 89 to 91 | `type/host` | `Of(asked)` answers `same`, `www` or `other`. The only place a name is judged |
| 92 to 96 | `type/proxy`, `type/ip` | Settled once, first of all. `request.IsSecure` is what a cookie and the https header ask |
| 97 to 103 | `type/origin`, `type/request/origin` | The server's own, a named one, or another. A named one's headers go with every answer, an error's too |
| 104 to 106 | `type/answer` `Header`, `Open` | Said in the one place a head is sent, unless the program said that header itself |
| 107, 108 | `type/connection`, `code/Kestrel.cs` | One count for both ports, taken before a byte is read |

`code/Kestrel.cs` is still the only file that knows ASP.NET. `IWebserver.Listen` takes the certificate.

## In the locked core: one behaviour fix, no new member

`type/item/setting/this.cs`, private `Apply`: an option's setter may refuse a value by throwing an `AppException`, and its error is the step's answer. Before, .NET wrapped it. `http.port` and `connection.concurrent` need it.

**The surface golden is re-pinned** (`5236b924c`): nine lines, all the webserver's own, in the part that says what a program sees. The settings `http.port` (120), `proxy` (123), `origin` (124) and `connection.concurrent` (126), and `%server.http%` (120), which stands there as `clr`: what listens is the provider's own object, and no plang type. No C# member of the locked core is in it.

`proxy` and `origin` are each one value that reads a text or a list of texts, not a `list<…>`: a typed list makes its rows only when they are read, so `"abc"` would have failed at the first request and not in the step.

## Settled by me

- `host 0.0.0.0` opens no plain port: it has no name to send anybody to. With `http.port` set, the `error` channel says so.
- `www.` is sent on over plain http too, when the server has a name. From a named proxy it isn't: that one may ask by any name.
- A server whose host is a loopback number takes `localhost` too.
- 403 for another website's page comes after 404 and 405, and before 401.
- An OPTIONS from another website is answered as before: 405 with `Allow`.
- `X-Forwarded-Proto`: the last value counts. An address in `X-Forwarded-For` that doesn't read ends the search, and the proxy's own address is who asks.
- A key with a password is refused, by name, with no word from .NET about it.
- A renewal asks nobody for a permission: the permission module is asked first, with no event, and the gate only after its yes.

## For the architect and security

- **HSTS on `localhost`.** An https server on `localhost` says it too, so the developer's browser then wants https from every port of localhost for 30 days.
- A hard link to the server's key, or a copy of it, under a name that isn't a key's is sent: nothing on the disk says it is the key.
- After a renewal the old key is known only by its ending. certbot's `privkey1.pem` has it.
- Each refused request from another website is a line on the `error` channel, so a visitor can write many.
- The Windows way of holding a key (`OperatingSystem.IsWindows()`) has not been run.

## Tests

All 112 cases of the stage have their bodies, none removed or renamed. Added: the five later rulings (`APostFromItsOwnWebsite_BehindAProxy_RunsTheGoal`, `AKeysName_IsNeverSent`, `ItsNameWithAnotherPort_IsAnswered`, `OnThePlainPort_AnotherName_Is421`, `TheConnectionLimit_IsForBothPortsTogether`), `ANumberTheSettingCantBe_FailsTheStep`, `AWebsiteInAVariablesList_IsNamed` and `AProgramReadsThePlainPort`.

Changed, since a server now judges its name: the older raw requests that said `Host: x` say `Host: localhost`, and `TheAddressNeverTakesItsNameFromTheHostHeader` asks as `127.0.0.1:1` where it asked as `evil.example` (now a 421, which has its own test).

**Seen red** (code broken, then put back):

| Row | Broken | Red |
|---|---|---|
| 81 | the server's key isn't looked for | 4 of 4 |
| 83 | sent to the target alone, without the server's address | `//evil.test/x`, and row 82's. `/\evil.test` is a 400 before that |
| 89, 90 | the name isn't judged | all seven, and `evil.test` |
| 90 | a server for this machine takes any name | `evil.test` |
| 92 | anybody's headers are believed | its own test, and two more |
| 93 | the first address in place of the last | both cases with two addresses |
| 98 | another website's POST goes through | 5 of 5 |

The two tests of stage 4's leftovers (`AnEndedAnswer_IsNotCutOff`, `AnEndThatStandsStill_IsLetGo`) were not run against the old code.

## OBP

Patterns: the value answers (certificate, host, proxy, origin); a birth fact, not a search (`ip.Proxy`); one question, one answer; another module's options are its setting class. Smells checked against the diff: glued name, creative name, naked collection, middleman, flat copy, raw hand-off, stray helper, broken seal, opened box, late stamp, fork, second answer, verb+noun: none found. No new static but the `Internal` each hidden type has.

New names: types `certificate`, `host`, `proxy`, `origin`, `origin.website`, `port`, `connection`, `request.origin`, `setting.http`, `setting.connection`; members `webserver.Http`, `.Connection`, `.Name`, `.IsKey`, `request.IsSecure`, `.IsProxied`, `answer.Header`, `message.Host`, `.IsSecure`.

## The gate

`./dev.sh full` on `5236b924c`; what follows it is only reports.

| Suite | Total | Red |
|---|---|---|
| Modules | 9554 | 1: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (red in the baseline too) |
| Types, Wire, Data, Generator, Runtime | 1479, 726, 1024, 207, 1671 | 0 |
| plang --test | 690 | 0 (685 pass, 1 skipped, 4 stale: `Proxy`, `Origin`, `OneAddress`, `SafetyHeaders`, the builder's to build) |
