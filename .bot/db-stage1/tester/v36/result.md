# tester v36: run 11. PASS

Code judged: 85aad3797 (source as at 058e502de; only `.bot/` and bench rows after it).

## The check (point 2): it holds, and its tests catch its breaks
`BuildSourceTests`, 85/85 before and after. Env-switched breaks in `goal/step/this.Validate.cs`, `Texts`, with the baseline among them, all reverted:

| Break | Red |
|---|---|
| names not judged (the fix reverted) | 7 |
| only `Source` judged, not `Name` | 3 |
| only `Name` judged, not `Source` | 4 |
| name compared with its case (both `Contains`) | 2 |

Skipping or piecewise-judging a name with variables changes nothing: a name's `HasVariable` is false, so it is judged whole.
A throwaway probe (removed) showed it: `users/%x%` is refused on a step that has `%x%` and doesn't say `users/`,
and `clients/%x%` on one that says `users/%x%`. A `Source` left out of a step that says `users/%x%` is refused for the variable.

## Read
- `ValueInTests` and `statement/this.cs`: the tests assert the error key, the message and that nothing was saved, or what the column holds. No false green seen. Not mutated (the brief).
- The gate (`coder/v36/gate-tests.md`): one red, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, in the baseline. Not re-run. No coverage run.

## For the architect (none blocks, none needs a change in this branch's code)
1. The llm tests did not run as `--test.setting.llm=live`, which the brief asked for: the builder has no key in the environment. They ran live as ordinary goals (builder v16: 12 with the cache skipped, `LlmCache` without the switch). The test-mode live run is still to do by someone who may.
2. Builder v16: `test/.data`'s saved llm setting answers `SettingsUnreadable`. Cause not verified; if it is the merge, a developer with a saved key meets it on upgrading. Worth one look before runtime2.
3. Security 22 (a name that is a piece of the step's words) and builder v16's lone `write to %x%` say "backlog"; I didn't find either in `.bot/architect/backlog.md`.

Time: about ten minutes plus the writing; most was three builds of the Modules tests.
