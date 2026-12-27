# schema, stage 4: what a missing field stops

From reading only (nothing built or run), 2026-12-24. A search of `os/`, `test/` (not `test/plan/schema`) and `PLang.Tests`; the main rows spot-checked. A full run with the change in place settles it.

**Short:** `os/` breaks nowhere (48 dotted or indexed reads). `test/` has one test file that pins the old answer. `PLang.Tests` has 9 tests that break and 3 that may.

`%!…%` names already check the whole path (`never-set`), except `%!data%` and `%!buildData%`.

## `test/`

| Where | Step | Breaks |
|---|---|---|
| `module/condition/if/MissingIsEmpty.test.goal` (both ifs on `%event.guest%`) | `is empty`, `is not empty` on a missing field | yes. It pins decision 463 |
| `module/on/cache/basic/Start.goal:5,8,12,15` | `%fileData.Value%`, `%keyData.Value%`: a text has no `Value` | yes, a stale path in a manual sample |
| `module/llm/LlmSchema.test.goal:8` | `%result.sentiment% is not null` | only if the model leaves it out, and it fails then anyway |

## `PLang.Tests/Modules/App/Modules/`

| Where | What it pins | Breaks |
|---|---|---|
| `condition/IfHandlerTests.cs:305` | `%event.guest%` empty | yes |
| `condition/IfHandlerTests.cs:376` | `%event.guest% == null` | yes |
| `variable/NeverSetCallTests.cs` E4, E5, E11, E6 | `phone=%user.phone%` to a call: null there, exists or a default in the callee | yes: the caller stops |
| `variable/NeverSetCallTests.cs` E13 | the same, the callee stops | yes: the caller stops instead |
| `variable/NeverSetStepTests.cs:93` (A17) | `list.first`, `list.remove` on `%user.items%`: `NotA` | yes: another error first |
| `variable/NeverSetOwnNameTests.cs:131` (F9) | `%!data.phone% == null` | yes |
| `variable/NeverSetGoesThroughTests.cs:58` (C3b) | `%user.phone%`, `%user%` null | maybe: is a field of an empty parent missing? |
| `condition/IfHandlerTests.cs:386` | `VariableNotFound` | maybe: only the message's words |
| `variable/PlangsOwnNullTests.cs:33,51` | `list.add(%identity.tags%)` | maybe: only if a write counts as a read |

## Questions this raises

1. E4, E5, E11, E6 and E13 are `never-set`'s rows: a missing field handed to a call is null there. Stage 4 row 5 says the caller stops. They are reversed, not fixed.
2. C3b: `%user.phone%` when `%user%` is null. Not in stage 4's rows.
3. `MissingIsEmpty` is decision 463, from the os bot's report; its missing-field half is reversed.

## What 45e breaks (`as` a type on a dict or a list)

Nothing found. No dict is given `as number` or `as list`, no list `as dict`, and no dict `as text`.

- `test/` goals: 14 uses on a dict or list value, each its own type (`list` on a list, `list of path`, `dict` on a dict), most added by the builder to the `.pr`.
- `PLang.Tests` outside the schema tests: `StrictRunTests.cs:87,108` (`dict` strict on a dict).
