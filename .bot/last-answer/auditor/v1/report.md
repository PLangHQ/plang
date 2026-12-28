# auditor — last-answer v1: FAIL → coder

Read and run on 2d1a121d5 (code as of 1162a07bc). One thing decided isn't built (19). The rest waits for Ingi or is small.

## Previous reviews
| Bot | Read | My view |
|---|---|---|
| security (48b7ce2f7) | pass, one medium (decision 15) | agree on the medium. It read before 17: since then each goal's last answer is saved in a snapshot (A3) |
| codeanalyzer | stages 1-3, then 7f2b68f8f (needs work) | agree with "needs work" on the allowed set. It has not read 16, 17 or 18 |
| tester | not run | rows 35 to 39 ("red with each look taken away") are unchecked by anyone |

## Found during the audit, and fixed (checked)
- **F1, major, cross-file:** validator, OnToolCall, chunk and progress goals shared the program's `%!data%`; a retry sent the callback's answer (decision 16). Run before the fix: the second llm request held the validator's answer, not the file.
- **F2, major:** terminal run's on output, PlangOS's shell call, `{% callGoal %}` the same (16, 17).
- **F3, major:** under 17 `Variable.Remove` never reached a frame, so the build's walk couldn't forget `%!data%` (468992b24).
- After the fixes, the same probe: retry sends the file both times, recovery reads the file, a retried `call` gets the same item, a callback reads what it is handed.

## Open
| Id | Severity | What |
|---|---|---|
| A1 | major, pre-merge | **Decision 19 isn't in the code.** `goal/step/list/this.cs` still allows `variable.set` unasked (`Pick.Allow`), so `add %price% and %tax%` with a second answer that sets `%price%` builds and changes it. Only the builder's words are in (confirm templates). Row 60 |
| A2 | minor, pre-merge | **Decision 4's teaching is missing.** `os/system/modules/on/event.notes.md` doesn't say the goal's first `%!data%` is what came in, nor to keep it (`set %file% = %!data%`). Line 15 still calls `%!event!data%` "the value so far"; before an action or a goal it is now the dict of what comes in. A teaching edit re-runs the decider fixtures |
| A3 | minor, for security | A saved run now holds each goal frame's `%!data%` (18, on purpose): the content of a file just read, or an llm answer, is in the snapshot though no variable holds it. A secret is written as null |
| A4 | minor, docs | `%message%` remains in `Documentation/v0.2/io-channels.md:242` (known) and `build.md:115`. `events.md:23` as A2. `%where%`: none left |
| A5 | nit, architectural | `os/system/builder/BuilderChannel.goal`: `set %message% = %!data%` writes `%message%` into the writer's memory, where the old frame name ended with the run. The plan advises users the same line; the docs should say the name is the writer's after it |

## Held before.Start diff (waits for Ingi)
- **H1, pre-merge if taken as is:** each event that reads it calls `given` itself, so two program events make the properties twice: templates render twice, `%GUID%`/`%Now%` differ between the two events. Decision 12 says they are made by the first event that asks. Keep the answer of the first ask.
- H2, nit: `before.Start` then takes what came in two ways, `about` (a set, a write, a create) and `given` (a start).
- H3: it changes one behaviour beyond the argument: an action that can't be bound now fails before its events run, where they ran and the dispatch said why.
- Read only; it is made on older code and is not applied or run.

## Plan, rows, locked core
- Code matches the decisions otherwise. Locked core: `[Calculation]` / `IsCalculation` under 7 (Ingi's yes); `Allow` and the `Keeper` override are internal; the property list's bare null for a removed name is wire behaviour, no member. `[Implied]` and `before.Start`'s argument are not in.
- Row 22 reads a copy kept in the event goal's first step, not `%!data%` after the resume; its comment says why. Rows 57 and 58 came after it.
- Rows 24 and 25: run for real here on copies of the apps; both finish and write their lines.

## Run
- C# sweep on f5beea35d, keys unset: 10,912 tests, 5 red. Three `Key` rows (wait for Ingi). `ATeachingFileThatCantBeRead` (I run as root, so the unreadable file is read). `TheCallersData_AfterTheCall…`, fixed by 13fe23140: ReturnTests green on 2d1a121d5.
- Plang tests `plan/last-answer`, `channel`, `module/channel`: 27 of 27. The rest of `plang --test` was not run.
- Not compared with runtime2: no sweep of the parent.
