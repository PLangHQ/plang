# codeanalyzer v82 — identity-immutable: 06c4acfe9, 4bcaa4bde, 2bbac6d5d, 9ddacb446, c39d37d0c

One verdict per HASH. Full sweep at c39d37d0c (tip): C# suites green except two load flakes (load 32; both green alone:
PermissionCheckTests, VariableEventsTests' 10,000-names byte bound) and the known `ATeachingFileThatCantBeRead…`.

| HASH | verdict |
|---|---|
| 06c4acfe9 v81's three nits | PASS |
| 4bcaa4bde `write`→`copy` | PASS |
| 2bbac6d5d K3.4 | PASS |
| 9ddacb446 K3.6 | **NEEDS WORK** (small) |
| c39d37d0c K4 + 168 | PASS with nits |

## 06c4acfe9
`Landing(name)` now answers "where a write lands and what it holds there" for Bind, Ensure and Replace; Bind's four
branches are one. Read against the old Bind, each old arm maps (Data/non-Data × frame/memory, `hadPrev && same → no
change`). `SetValue` calls `Changed()`; `Binding` is one `Copy`. Pattern 12: the three answers are one. Pattern 11: none.

## 4bcaa4bde
Renames a local `write`→`copy`; nothing else. PASS.

## 2bbac6d5d
The two duplicate-name tests now assert their first Create and the archive; "main" is made first since an app's first
identity is its default. The archived test now archives. PASS.

## 9ddacb446 — NEEDS WORK
Mutations (reverted, tree clean):
- `Data.Check()` returns at once (no check at any open): `OwnRowSignatureTests.AnOwnRowChangedAfterSigning_IsRefusedOnRead`
  red, and 11 ArrivedSignatureTests red including `ACallbackWire_DecodedTwice…` (SnapshotSignatureInvalid). Both trusters rest on the open's check.
- Drop `await snapshot.Value();` in `snapshot.resume` (line 56): **all 42 ArrivedSignatureTests stay green.** Deletion test fails:
  either the line is dead (the open ran before, in `Follow`) or no pin hands `resume` a snapshot whose check has not
  run. The only pin of SnapshotSignatureInvalid goes through callback.start, whose Decode refuses first. A security
  line with no test. Fix: a pin that gives `snapshot.resume` a tampered snapshot directly, red without the line; or delete the line.
The own-row change (`!setting.Success` with the open's error as cause): guarded by the mutation above. Nothing else.

## c39d37d0c — PASS with nits
- Golden holds only 128/168: every changed line is `ReadContext` out, `View`/`Context`/`Source` on `IReader` and the
  readers, `Default.Read` classes and the `Read` delegate / `Of` / `Register(Read)` out. Nothing else moved.
- A write target's name still reads as a name: `variable.set` Name and `foreach` ItemName under marked rows, through real
  `.pr` files (`plang --test` module/variable and module/loop: Variables, VariableIndexing, LoopItemEnds…, BodyWrites…, ForeachEmpty
  pass). The variable reader takes `reader.Source?.Variable`, the same list as before; the text reader asks the row's own
  type's template mark (`Source.Type.Template`), where it asked the whole read's before. Same answer for a row whose type is its own.
- `kind.type` for csv answers table: `TableTypeTests` now asserts `r.TypeOf("csv") == "table"` and `TypeOf("xlsx")` null; green.
- Nit (pattern 12 / raw hand-off): 20 sites pass `reader.Source?.Origin` into `PrFormatOutdatedException` (Entry.cs 9, the
  action/step/goal readers 11). One `reader.Outdated(message)` would take them.
- Not mine, found on the way: two plang tests fail at this tip on decision 163, `goal 'InnerGoal' was not found in
  /module/variable/scoping/` (VariableScoping) and `'ProcessEntry' … /module/loop/foreach/dictionary/` (ForeachDictionary):
  the goal sits beside, not under, the caller's folder. Not K4.
- Read whole: not done (91 files); read the golden diff, IReader, data reader, variable Entry, source and the readers named above.
