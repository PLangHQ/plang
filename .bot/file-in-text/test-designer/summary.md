# file-in-text — test-designer v1

**What this is:** a file in a text is its content, a folder is its path, `variable.exists` asks the thing and
`variable.defined` whether the variable is set. Tests only. Plan: `.bot/file-in-text/architect/plan/start.md`.

**Plang (unbuilt, plang-builder's):** the 17 of `start.goal`, under `test/plan/file-in-text/`.

**C#** (nothing held back: a test of `variable.defined` reads its action from formal, so it compiles and is red):

| Rows | Where |
|---|---|
| 1, 7 | `Types/App/FileInTextTests/EveryTypeInTextAndExistsTests.cs` (types and values are `EveryTypeTests`') |
| 1 (image), 2, 3, 4, 6, 9, 10, 11, 12 | `Modules/App/Modules/file/FileInTextTests.cs` |
| 8 | `Modules/App/Modules/schema/SchemaExistsTests.cs` |
| 5, and the turned write-out test | `Runtime/App/CompareRedesign/Stage3_PathDemolitionTests.cs` |

Cut3 (`test/module/file/list/`) claims the folder's path, never names or contents.

**Green today, pinning what stays:** `variable.exists` of a value that is there, of the three noes, and reading
nothing; `%photo!path%`; row 1 for every type but file, url and directory.

```
variable.defined(Name=%path%)     // true whatever is on the disk
variable.exists(Name=%path%)      // asks the disk
```
