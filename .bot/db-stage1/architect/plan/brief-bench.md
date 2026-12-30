# The codeanalyzer's bench for the database

Ingi, 2026-12-30: "there should be a bench for db", written by the codeanalyzer. It's done after run 4 has passed and before run 5 starts, so run 5 is compared with it.

**What there is:** `Tools/Bench/run.sh` has a part `db`, which the coder wrote in run 2 (`Tools/Bench/mode/db/`). It calls the C# classes directly, on a database in memory. So it says what our SQLite code costs, and nothing about what a program meets: a step, a file, a start with `Setup`, many requests at once. Run 4 was to add an insert, a select and a loop through a step.

**From now on the part `db` is yours.** Write it as you'd want it for judging a review. There is still one part `db`: keep the numbers from C# that tell you something, and take out the ones that don't.

**What it has to say,** through built goals, on a file, each beside SQLite alone doing the same work on a file with the same settings:

| | What | Numbers |
|---|---|---|
| 1 | an `insert` step, and a `select … where id=%id%, return 1` step | time and bytes, each |
| 2 | 10,000 inserts in a loop | time and bytes |
| 3 | `select *` of 100,000 rows: the first row, a `foreach` over all, and what they weigh | time, bytes, held memory |
| 4 | a request app that selects a row and inserts one, 3,000 times, all on one file | time and bytes each; held memory at 0, 1,000, 2,000 and 3,000 |
| 5 | 100 requests at once, each reading and writing the same file | how many a second, the slowest of every hundred, and that none failed |
| 6 | an app's start: the first one, with 20 steps in `Setup`; each one after; and an app with no `Setup` | time and bytes, each |
| 7 | one insert with `%!db.setting.synchronous%` as `normal`, and as `full` | time |

- Row 4 is the one that finds a leak: memory that grows with the number of requests always blocks a review.
- An app that has no `Setup` and no database must cost what it did before run 4. The parts `birth` and `request` say that.
- The databases it makes lie in a folder of its own and are gone afterwards. No key, no network.
- Say how long the part takes, and keep it under two minutes, so it's run at every review.
- Find each number's noise band by running it at least five times on one commit, and write the bands in `record.md`, with the first row, on run 4's last commit.
- Look at the numbers as a reviewer would: where plang takes much longer than SQLite alone, name the part it goes to. That list is what I want most from this.

Later runs add to it: `update` and a whole list at once in run 5, and in run 7 what 1,000 users' databases cost to open and to keep.

Only `Tools/Bench/` changes. What you find in production code goes in your report, not in a fix.
