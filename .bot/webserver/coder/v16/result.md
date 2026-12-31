# v16: the codeanalyzer's findings on stage 6

Code: `5c23a0868`. Webserver C# tests 518 of 518 (510 before).

| # | Now | Where |
|---|---|---|
| 1 | `%server.http%` is a plang value, `webserver.http`, with `port`. No provider's object is seen by a program | `type/http/this.cs`, `type/webserver/this.cs` |
| 2 | A number of version 6 stands in `[ ]` where the name goes in an address, so `https://[::1]` is the server's own | `type/host/this.cs` |
| 3 | One reading of a written address, for proxy and ip. `::ffff:127.0.0.1` and `::ffff:127.0.0.0/104` hold | `type/address/this.cs` |
| 4 | `message.Authority` is what is asked for; `Host` and the website's judging read it | `type/message`, `type/request/origin` |
| 5 | `IsSecure` is settled with who asks | `type/request/this.cs` |
| 6 | `_context`, `_stat`, `Stat`, `characters`, `origin`, `End(204)` | `type/certificate`, `type/request`, both `origin` |
| 7 | The array is gone | `type/route/static/file/this.cs` |

**What a developer may notice:** a proxy with a port (`"10.0.0.1:80"`) is still refused by the step, and so is a mapped
network wider than version 4 is (`::ffff:10.0.0.0/8`), which used to be taken and never matched.

**Tests, each seen red under a mutation (reverted):**

- `AServerWithBothPorts_IsWritten`: `%both%` to json, to plang, by `output.write`; `%both.http%` to json.
- `APostFromItsOwnWebsite_AtAVersion6Number_RunsTheGoal`; `https://[::2]` still gets 403.
- `AVersion4ProxyWrittenAsVersion6_IsBelieved`, three ways of writing it.
- `AProxySettingThatIsNoAddress_FailsTheStep` has three more it refuses.

Existing tests changed only where `Http.Port` is now a `number` (`.ToInt32()`). None is removed or weaker.

**The surface golden** moved with decision 120: `.http` from `clr` to `webserver.http`, and that type with `.port`.
Nothing in the locked core changed.

**Birth bytes:** the +44 KB of stage 6 is a line in the backlog. `webserver.http` adds to it; the bench is the
codeanalyzer's, so it isn't measured here.

**Names new here:** `http`, `address` (`Ip`, `IsMapped`, `HasPort`), `message.Authority`, `certificate.Context`, `Stat`.
**Smells looked for in the diff:** creative and glued names, second answer, raw hand-off, clr leak, late stamp, stray helper, fork.

**The gate:** `./dev.sh full` on `5c23a0868`. Modules 9562, 1 red (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`,
red in the baseline too). Types 1479, Wire 726, Data 1024, Generator 207, Runtime 1671: 0 red. plang --test 690: 689 pass,
0 fail, 0 stale, 1 skipped.
