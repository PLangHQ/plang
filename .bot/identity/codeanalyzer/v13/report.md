# codeanalyzer v13 — 5495bbd35 (the writers) + 35d52b7ef (Value() reads, data.Open() gone), decision 102, at 36d69c797

Pattern: the value answers (8), one question one answer on the element (12), lazy (11), stray/second door. Verdict: **NEEDS WORK** (two unpinned additions and one second answer; nothing line-wrong).

## Checks asked
1. **No writer asks Value() before writing**: `View.Out` and `Template` (`View.cs:374-394`), `text.Encode`, `http.Save`, the test channel now settle, `Peek()`, `Open(context)`, then write. grep of `.Value()` over channel, format, path, content, wire, View and the file/output modules finds only reads of real inputs (a question, a stat, bytes), no write path. PASS.
2. **The held read on a shared source**: `_read` (`item/source.cs:358`) is a `ConditionalWeakTable` per context, written only by `Open`, read only by `Held`, which only `Write(IWriter)`, `Write(jsonl.Writer)` and wire's two pastes call: never handed out. One answer per context, but see 1 (it is a second holder of what Data keeps).
3. **EnumerateItems' `is source`** (`data/this.cs:~537`): not the honest "not yet read": it is a type check in data. The same question is already `item.IsFinal` (`source.IsFinal => false`, `source.cs:131`), which `Operator.cs:176` asks (`Peek() is { IsFinal: false }`); the comment also says a template container "is walked as it is" while a wire IS a source, so it takes the branch. Pattern 12: ask `!walked._item.IsFinal`, drop the type name. (data's `HasRaw`/`RawUntouched` are the same `is source` twice more, older, `data/this.cs:468,479`.)
4. **A signed json relayed untouched stays byte-identical**: yes: `kind/json/source.Open => default` and its raw writes. Mutation: `Open => base.Open` → `JsonContent_OnATextChannel_IsItsCharactersAsWritten` red (Wire). Pinned.
5. **Re-pins keep their claim**: `ContentThatIsNoJson_IsRefused` moved to Value() with `…IsNeverWrittenBroken` added: both claims kept. The two url tests and `Render_AJsonFile` pin a weaker claim by decision (the dict, its history holding the {item, json}; the render's `Peek`). Fine.

## Findings
1. **(12 / 11) stored twice**: `source._read` holds what a source stands for, per context, beside `Data._item` (which `Value()` now narrows to the same parse, `Value()` keeps it) and beside `kind/json/source._opened` (the json parse per context). A write through `Open` reads the value into `_read`; a `Value()` on the same source in the same context reads it again into the Data. Three holders of one parse. Not wrong, but the table in `source` exists only so a write can hold what it opened without narrowing a Data: say that in a line, or let Out ask the Data for its read once (it already holds `_item`).
2. **(deletion test) unpinned**: `View.Out`'s `value.Open(writer.Context)` cut → no test red (sweep: only the baseline). `source.Write(IWriter)`'s `Held` line cut → no test red. The overrides were re-pinned in the surface golden, but nothing runs a declared literal (`set %d% = {"a":1}` written as json/yaml/text) through Out and compares: the claim of 102's second paragraph ("written as the dict, through the file's format; the store keeps it as written") has no test. Coder: a C# test per writer (json, jsonl, text), plus a store write that keeps the literal.
3. **(12) EnumerateItems `is source`**: as above.
4. **Nit, locked surface**: three virtual overrides re-pinned with Ingi's yes (102); no further addition.

## Sweep
Modules red baseline `ATeachingFileThatCantBeRead…`; Runtime `Q2b_AUsersFirstTouchIsACopyFromTheOs…` red in the full sweep, green alone (15/15): load; Types 1050, Wire 656, Data 880, Generator 191 green. `plang --test` 324 / 323 / 0 fail / 1 skipped. Bench not run: load 4.3 (rule: under 3).
Mutations (announced, reverted, `git status` clean): M1 json `Open` → base: Wire red (pinned); M2 `Held` line cut in `source.Write`: nothing red; M3 `value.Open` cut in `View.Out`: nothing red.
