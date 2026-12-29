# file-in-text — test-designer v1

**What this is:** a file in a text is its content, a folder is its path, and `exists` asks the value. Tests only.
Plan: `.bot/file-in-text/architect/plan/start.md`.

**Plang (unbuilt, plang-builder's):** the 14 of `start.goal`, under `test/plan/file-in-text/`.

**C#** (nothing held back: part 3 asks through the operator and formal, so it compiles without `Exists`):

| Rows | Where | Red now |
|---|---|---|
| 1, 7 | `Types/App/FileInTextTests/EveryTypeInTextAndExistsTests.cs` (types and values are `EveryTypeTests`') | row 1: file, url, directory (the other types already agree); row 7: all |
| 1 (image), 2, 3, 4, 6, 9, 10 | `Modules/App/Modules/file/FileInTextTests.cs` | all 11 |
| 8 | `Modules/App/Modules/schema/SchemaExistsTests.cs` | all 3 |
| 5, and the turned write-out test | `Runtime/App/CompareRedesign/Stage3_PathDemolitionTests.cs` | both |

Cut3 (`test/module/file/list/`) now claims the folder's path, never names or contents. `Directory_StoreAndDebug_NeverList`
is gone into row 5: it read `directory.Listed`, which the plan removes.

```
condition.if(Left=%form.phone%, Operator="exists") { … }     // a field not sent: no
```

**Open for the architect:** row 10 refuses `assert 'a.txt' exists` (no variable), though it asks the disk and so can
answer differently between runs. Written as the plan says.
