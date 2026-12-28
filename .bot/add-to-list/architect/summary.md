# add-to-list: the log

`add %order% to %log%` in a goal that doesn't show what `%log%` holds (a goal another one calls) is built as `file.append(Path=%log%)`, and the run stops with "Cannot convert list to path". It's a regression in runtime2, from the teaching of `file.append` (`two-answers`, `json-append`), found by the test designer in `loop-once`'s tests on 2026-12-28.

**Done, 2026-12-28.** The cause was in the text the decider reads: file's module line said "add to the end of", two of `file.append`'s examples began `add %order…`, and nothing said that adding to a variable is the list's. One sentence in each of the two module lines settled it: 200 builds, every step the right action, a file never the list. No decision was replaced.

A small branch off runtime2 (b945a4d1e), worked the lighter way: teaching only, by plang-builder. It goes in before `loop-once`, whose `.pr` files are rebuilt after it.

| # | Decision | From |
|---|---|---|
| 1 | **`add` or `append` to a variable is a list, unless the step or the goal says it's a file.** `add %order% to %log%` is `list.add`, also when nothing shows what `%log%` holds. It's a file when the words say so: `append %line% to file %path%`, `to 'app.log'`, or a variable the goal shows to be a path | the architect, 2026-12-28: it's what the words meant before `file.append` was there, and what a developer means by them |
| 2 | The whole text the decider is sent for such a step is read first, and what is wrong or said twice there is fixed before a sentence is added | the standing rule (CLAUDE.md, "A step builds wrong") |
| 3 | It's measured with the variable set in the same goal and with nothing shown, in English and in Icelandic, 20 of each, for a list and for a file. The case with nothing shown was never measured, and that's how it got in | the architect, 2026-12-28 |
| 4 | A called goal that adds to a variable holding a file path set elsewhere is built as a list. Nothing in that goal shows a file, so a person reading it would say list too | plang-builder named the cost; the architect, 2026-12-28 |
