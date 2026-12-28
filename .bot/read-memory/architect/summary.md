# read-memory: the log

The plan is `plan/start.md`. Found by the tester on `json-append`, 2026-12-28, and older than that branch.

| # | Decision | From |
|---|---|---|
| 1 | A branch of its own, after `allow-list` and before `kept-values` | Ingi, 2026-12-28: "Yes, you can put them there" |
| 2 | The cause: the parsed value holds, through its history, the content whose table holds it, for as long as the context lives | the codeanalyzer, run; read by the architect |
| 3 | The locked core gets nothing. The coder picks the cut | the architect, 2026-12-28 |
| 4 | Built on planghost, by a coder and a codeanalyzer | Ingi, 2026-12-28: "let's send those 2 tasks to the new computer and see if it can do it" |
| 5 | **Reads side by side still run out** (the tester, run at c15c00334: 400 with a cap of 1 GB). Two holders, found by the architect by reading, not run yet: (a) `foreach … in parallel` keeps every item's task until the last one ends, and an item that went well answers `child.Ok()`, whose Data holds that item's context, so its first frame and every variable in it (`PLang/app/module/loop/foreach.cs`, `Started`); (b) a Data taken out of another keeps it as its `Parent`, and so does each copy (`PLang/app/data/this.cs:107`, `:723`), so `%c% = %seen.count%` holds all of `%seen%`. The test for tasks side by side didn't see (a), since it counts after the whole loop has ended | the architect, 2026-12-28 |
| 6 | (a) is fixed in this branch, by plang-coder here: an item that went well leaves nothing of itself behind. A test counts while the loop still runs | the architect, 2026-12-28 |
| 7 | ~~(b) also holds without tasks: a program that keeps one field of each file keeps every file~~ Wrong, see 8 | the architect, 2026-12-28 |
| 8 | **Run by the tester at c15c00334:** side by side, with `%seen%` and `%c%` both set to 0 at each item's end, 400 finish at a peak of 254 MB, so (a) and (b) are the two holders and there's no sign of a third. One at a time, a field of each file added to a list stays flat (129 MB at 400), and so does one variable written over (137 MB). So (b) holds one file for each variable that holds a field of it, and no more. With (a) fixed an item's variables go with it, so this branch leaves `Data.Parent` alone; it's in the backlog, with cleanup branch (5) | the tester, run; the architect, 2026-12-28 |
