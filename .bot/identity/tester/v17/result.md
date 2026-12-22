# tester v17 — identity at ba13d8e5a: FAIL (missing pins; no red)

## Runs
`env -u OPENAI_API_KEY ./dev.sh full`:

| Modules | Types | Wire | Data | Generator | Runtime | plang --test |
|---|---|---|---|---|---|---|
| 1671, 1 red (the known one) | 1058 | 688 | 932 | 195 | 1435 | 332: 331 pass, 1 skipped |

No coverage run (the coder was waiting for the machine).

## Findings (ran: each condition broken, Modules/Runtime/Types/Wire/Data + plang --test stayed green but the known red)
The code is right as written in all six; the pins are missing.

1. `module/permission/type/permission/this.cs` `Allows`: drop `Verbs.Contains(verb)`. A held or glob read permission would write and delete. Major.
2. Same line: drop the identity compare. A permission for another app counts. Major.
3. `module/permission/code/Default.cs` `Counts`: drop `given.Covers(place)`. One `y`, or any glob, covers every path. Major.
4. `type/item/path/this.Authorize.cs` `named && AskedByOs`: drop `named`. Every os goal is trusted for any path handed to it. Major; same line on runtime2.
5. `type/item/path/Glob.cs` single `*`: let it cross separators. `/data/*` covers `/data/a/b`. Major; same line on runtime2.
6. `module/permission/give.cs` no verbs named: give all four. Major.

The architect reported 1-3 pinned on `identity-store` (a2048dee2) and 4-5 being written; I have not run those pins.

## Minor
7. (ran) `RealPathGateReCheckProbeTests.cs:198`: when the os folder is writable, `os/plang-probe-should-not-exist.txt` is written and left, so `ALinkToTheOsFolder_WrittenThrough_IsNotWrittenUnasked` stays red in later runs.
8. (read only, for security) `Default.Keep` files a path holding `*`/`?` as a glob, and `Counts` covers by glob. An app refused a read of `/dir/**` that gets a `y` or `a` holds everything under `/dir`. The prompt shows the path as asked.
9. (ran) The sqlite `Deactivate` crash: `sqlite-crash.txt` holds one stack (`Create_DefaultTrue_BecomesDefault`, via `store.sqlite.Wal`). Identity tests were also red in two other early mutation runs and did not repeat on rerun; those logs were overwritten, so their cause is not confirmed.

## Broken and caught
Expiry (held), giver compare, `Run != held`, held permissions shared across executions, `App(path) => this`, os folder writable, the gate's store refusal, `.DATA` as a store, `Keep`'s unsigned refusal, `[Binds]`.

## Read, not mutated
Decision 178 (`ReadIgnoreNonceTests` covers leak, expiry, tamper, the app's expiry), the handler's `.pr` give steps match their text, the plan's permission `.goal` tests assert key, verb and the second ask.
