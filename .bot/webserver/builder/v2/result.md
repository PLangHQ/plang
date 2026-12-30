# webserver, stage 2 run 1 (builder)

## The 14 plang tests

Every goal of the 14 built right on the first pass, with no teaching. All 14 pass. The other 16 are run 2's and stay stale (not built).

## Measured live, three times each, `cache=skip`

| Step | Came | of 3 |
|---|---|---|
| `write out %!user.path%` / `.text` / `.url` / `.query.page` | `output.write` of it | 3 |
| `set %page% = %!user.path.query.page%` | `variable.set` | 3 |
| `write out %!user.identity%` / `set %caller% = %!user.identity%` | read as written | 3 |
| `if %!user.identity% is empty, write out "nobody"` | `condition.if isempty` with its body | 3 |
| `write out %Identity%` / `%MyIdentity%` | read as written | 3 |
| `set user as developer` | `variable.set(%!user.developer%, true)` | 3 |
| `if %!user.developer%, write out "hello developer"` | `condition.if` with its body | 3 |
| `%!user.data.name%`, `.ip.proxy`, `.cookie.theme`, `.header["User-Agent"]` | read as written | 3 |
| `start webserver, port 0, on start call Configure, write to %server%` | `Port=0`, `OnStart`, set | 3 |
| `write out "port %server.port%."` / `%server.host%` / `set %port% = %server.port%` | as written | 3 |
| `set %!webserver.setting.stop.wait% = 1 sec` | `variable.set` | 3 |
| `start a web server on any free port, run Configure when it starts, …` | **before: no `Port`**, so 8080; after: `Port=0` | 0, then 3 |
| `select * from users where identity=%!user.identity%, …` | `database.select` / `.query`: no database module | 0 |

The one teaching change: `webserver/start.notes.md`, `Port`.

## For the architect

1. **`test/.data` and `os/.data` can't build here:** the identity row doesn't verify (`SettingSignatureInvalid`). The signature change of this run is to the nonce's cache, not to signing. I built in a throwaway app at the same relative paths and copied the 14 `.pr` files into `test/` unedited, as the coder did for `user.pr`. I didn't touch either `.data`.
2. `ANumberInThePath.test.goal` leaves `number-ran.txt` beside itself after each run (it deletes it at the start, not the end). Harmless, shows in `git status`.

## The gate

`./dev.sh full` on `e149d8559`:

| Suite | Total | Red |
|---|---|---|
| Modules | 7379 | 70, as the coder's: 68 stubs of run 2, `AListOfAddresses_TakesOneFromAVariable`, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` |
| Types, Wire, Data, Generator, Runtime | 1311, 714, 990, 207, 1681 | 0 |
| plang --test | 597 | 0 (580 pass, 1 skipped, 16 stale: run 2's) |

The keys: saved in the throwaway app, the first command ending in `MissingLlmKey` and the second building. The app and its `.data` are deleted.
