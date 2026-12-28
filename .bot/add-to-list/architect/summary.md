# add-to-list: the log

`add %order% to %log%` in a goal that doesn't show what `%log%` holds (a goal another one calls) is built as `file.append(Path=%log%)`, and the run stops with "Cannot convert list to path". It's a regression in runtime2, from the teaching of `file.append` (`two-answers`, `json-append`), found by the test designer in `loop-once`'s tests on 2026-12-28.

A small branch off runtime2 (b945a4d1e), worked the lighter way: teaching only, by plang-builder. It goes in before `loop-once`, whose `.pr` files are rebuilt after it.

| # | Decision | From |
|---|---|---|
| 1 | **`add` or `append` to a variable is a list, unless the step or the goal says it's a file.** `add %order% to %log%` is `list.add`, also when nothing shows what `%log%` holds. It's a file when the words say so: `append %line% to file %path%`, `to 'app.log'`, or a variable the goal shows to be a path | the architect, 2026-12-28: it's what the words meant before `file.append` was there, and what a developer means by them |
| 2 | The whole text the decider is sent for such a step is read first, and what is wrong or said twice there is fixed before a sentence is added | the standing rule (CLAUDE.md, "A step builds wrong") |
| 3 | It's measured with the variable set in the same goal and with nothing shown, in English and in Icelandic, 20 of each, for a list and for a file. The case with nothing shown was never measured, and that's how it got in | the architect, 2026-12-28 |
