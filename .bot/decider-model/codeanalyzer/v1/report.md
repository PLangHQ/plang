**Verdict: FAIL** (production code is right; one of the plan's four tests guards nothing)
**Next bot: coder**

Judged at `ea027a1cc`.

## Against the plan

| Plan | Result |
|---|---|
| `Model` in the decider's setting, `jev-latest`, tagged as `Endpoint` | done |
| Option `Model` on `llm.decider` gone; `TypeSafe` reads the setting | done; no caller left in the repo |
| Order settings are asked in unchanged | yes |
| Tests 1, 2 red before | **seen**: with the old option put back both fail, test 1 receiving `gpt-6-luna` |
| Test 3 | done |
| Test 4, saved and read back | **hollow**, finding 1 |
| Builder: four `model` defaults gone, rebuild only | done; the diff shows no module or action change |
| Builder: proof with keys | reported passed; not re-run by me |
| Docs, three places | done |

## Findings

### 1. Pattern 1 (saved data maps by a view and its tags): the saved model is never read from disk. Caused by the branch.
`PLang.Tests/Modules/App/Modules/llm/DeciderSettingTests.cs:125` `ASavedModel_IsReadBack`

`Save` keeps the instance it was handed in memory, and the test reads from the same app, so `[Store]` is never exercised.

**Mutation:** `[Out, Store]` → `[Out]` on `Model` (`decider.setting.cs:44`). All 12 tests in the class stay green, while a
second run would ask with `jev-latest` instead of the saved model.

**Fix, checked with a throwaway probe** (green on the branch, red with the mutation, `received "jev-latest"`): save on an
on-disk root and read from a new one, as `SettingsDataTests.ASavedSetting_LivesInTheSettingsOwnStore` does.

```csharp
await using (var first = global::PLang.Tests.Root.App(folder).TestSigning()) { /* set, save */ }
await using var again = global::PLang.Tests.Root.App(folder).TestSigning();
var read = await again.actor.list.System.Context.Setting.Get<decider.setting>();
```

`Parent.App(...)` will not do: its store is in memory. `ASavedKey_IsReadBack` (`:138`, older, same file) has the same
shape by reading (not mutated); fix it with this one.

### 2. Smells in touched files (small, same pass)
- `os/system/builder/BuildGoal/Decide.code.md:36-38`: three paths under `PLang/app/module/action/`, which does not exist
  (`module/build/pick.cs`, `module/ui/code/Fluid.cs`, `module/file/read.cs`). The branch fixed the same error on line 35
  only. The same file's step table and line numbers no longer match `Decide.goal`, and it has no stage 3.
- `Documentation/v0.2/code-modules.md`: `code/TypeSafe.cs:31` for the key ask (it is line 26); `app.RunGoalAsync` in the
  next paragraph is not in `PLang/app`.

## OBP
- Pattern 12 (one question, one answer, on the element): met. Which model the decider asks with is the decider's setting.
- Pattern 7 (one new need beside an existing mechanism): met. The option was replaced, not added beside.
- Shape smells on `decider.cs`, `decider.setting.cs`, `code/TypeSafe.cs`: glued name no, creative name no, naked
  collection no, middleman no, cross-file lock no, stored twice no, split lifecycle no, flat copy no, raw hand-off no,
  stray helper no, broken seal no, opened box no (`State`, `Endpoint`, `Model` go on as plang values), clr leak no, late
  stamp no, envelope no, fork no, eager placement no, second answer no, verb+noun no.
- ObpScan `TypeSafe`: 0 name, 0 shape.
- Root cause: the fix is at the producer (the option that borrowed llm's setting is gone), not a guard at a consumer.

## Locked surface
- Added non-private member: `llm.decider.setting.Model` (module-owned; the architect's plan).
- Removed: the option `llm.decider Model` (catalog; golden re-pinned; the plan). A program that wrote
  `llm.decider ... Model=` is now refused; none in the repo.

## Tests and bench
- Full run: the builder's, on this tree: only `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (root, known).
  The coder's summary does not give the counts the task asked for.
- Bench (`sweep`, `ptest`; the diff is on no birth or request path, and has no build files): sweep 104.4 s (parent row
  131.2 s), 6,701 Modules with the one known red, other suites green; `plang --test` without llm 3.9 s, 453 pass, 0 fail
  (recent rows 4.1–5.6 s). The first row's plang cell is `-`: the console binary was missing when that part ran.

## Seen, not the branch's to fix
- The rebuilt `start.pr` has a new `Unsure` warning (step 12, `list.add`, 0.98) and `retry` 0 → 1 in two limit defaults.
