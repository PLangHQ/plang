# kept-values v2 — the review's findings, and one more

| # | Finding | Done |
|---|---|---|
| 1 | A dump read the file, and failed on a gone one | `View.debug` overrides `Content` as `snapshot` does. 6 tests, all red first |
| 2 | `Record` named `setting` by class | `type/item/setting/serializer/Reader.cs` (internal) answers for a bare setting; `Record` has one rule: a value, or a decline. With only the class check taken out, 1 of the 5 cases was red |
| 3 | The waiting question, untested | Tested (`GateContentWaitsTests`). `content.Open` had the same hole: saved as json or text, the save succeeded and wrote the file's own path as the content (2 of 3 red first). Both now ask one private `Refusal`. The question itself is still dropped: backlog |
| 4, 5 | Comments, the assignment in a ternary | Done |
| 6 | Two phrasings of one decline | One wording, `Record.Nothing` gone. The sentence still stands in both `View.Make` and `Record`: sharing it takes a new member |

## Found by a class v1 didn't run

`plang --test.enabled=5` stopped with .NET's `FormatException`. v1 made it: the `bool` reader refused every value it can't make, also one already held and written on a member. `StartTests` pins that line as a plain run. The `bool` and `number` readers now refuse only what is read in its written form (`reader.Source`), which is what the plan's row 4 asks. Whether a member write should refuse too is in the backlog.

## Tests

| Run | Total | Failed | Skipped |
|---|---|---|---|
| The branch's own classes (Modules) | 140 | 0 | 0 |
| Modules, neighbouring namespaces | 4995 | 0 | 0 |
| Runtime, settings, identity and context | 242 | 0 | 2 |
| Wire, whole (with `SurfaceTests`) | 698 | 0 | 5 |
| Types, whole | 1112 | 0 | 4 |
| Data, whole | 987 | 0 | 7 |

Wire, Types and Data ran whole, more than the task's "classes around them". Not run: the Generator suite, the rest of Modules and Runtime, the analyzers, `plang --test`.
