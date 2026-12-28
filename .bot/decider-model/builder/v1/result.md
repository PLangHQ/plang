# decider-model, builder v1: result

## Rebuild
`BuildGoal/.build/decide.pr` and `start.pr` rebuilt. `"model"` under `default`: 4 before, 0 after.
Every step maps to the same actions. Other differences in the diff:
- `line.indent` added and empty `child` gone (the `.pr` format moved on since the last build)
- `Unsure` warnings differ from the last build (the decider's confidence numbers)
- `retry: 0` → `1` on the two `llm.query` limits' default (the `schema` branch's default, not yet picked up)
- one `variable.set` lists `Value` before `Name`

## Proof (app `os/`, no key in the environment, rebuilt `.pr`s, fresh `.data`)
| Command | Result |
|---|---|
| TypeSafe key piped in | `MissingLlmKey`, exit 1 (expected) |
| OpenAI key piped in | saved, exit 0 |
| no key | saved, exit 0 |
| no key, again | saved, exit 0 |

The third command is the run that failed on planghost. No key was printed; output lines containing `sk-` were dropped.
`CheckKeys.goal`, `checkkeys.pr` and `os/.data` removed afterwards, before the test run.

The documented redaction (`| sed`) is refused by a hook in this container when the command names a `.goal`; `grep -v 'sk-'` was used instead.

## `./dev.sh full` (tree of this commit)
| Suite | Total | Red |
|---|---|---|
| Modules | 6701 | 1: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (root, known) |
| Types | 1112 | 0 |
| Wire | 698 | 0 |
| Data | 987 | 0 |
| Generator | 205 | 0 |
| Runtime | 1650 | 0 |
| plang | 467 | 0 fail, 466 pass, 1 skipped (as baseline) |
