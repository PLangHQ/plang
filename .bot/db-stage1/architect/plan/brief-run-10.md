# Brief for run 10: the words, the plang tests, and what is left

The last run of stage 1. The chain is coder, builder, codeanalyzer, security, tester. After it come the auditor, docs and the merge into runtime2.

**Read first:** `start.md` beside this file, its tests 9 to 18e; `../../coder/builder-handoff.md`; and in `../summary.md` 151, 162, 164 to 167, 170, 172, 176 to 184. Run 9 is read by the architect and stands (9eab2335b).

## What the developer sees

```plang
Setup
- create table products, columns: name(text, not null)
- create data source users/%user.id%, setup goal UserTables

Start
- select * from products where name starts with apple, write to %apples%
- set data source users/%user.id%
- insert into orders, product=%product%
- select * from products in data source data, write to %products%
- delete data source users/%user.id%
```

## Coder

1. **Whether a goal is cached is one awaited member** (183, Ingi has said yes). Plang's `%goal.IsCached%` and C# ask the same one: it opens the saved steps that no longer hold, then answers. `public bool IsCached` in `goal/this.cs` and the read by name in `goal/this.Item.cs` go. The surface golden is pinned again and names decision 183: `goal`, `goal.pattern`, `parent.goal`, and nothing else in it moves. The step `if %goal.IsCached%, return %goal.Cache%` and its `.pr` stay as they are, and so does `IsCached` on a step and on the step list.
2. **What the run refuses in a `create data source`, the build refuses** (security 18 and 19), in the same words, and nothing is opened for it:
   - a path in an app's store (`.data/.db/data/data.sqlite`), one that is no file, and a value too long for a folder;
   - a setup goal named with `..` (`x/../ShopTables`): one refusal, which both `Find`s of `goal/list/this.cs` ask.
3. **`SetupChanged` for a `create data source`** that was changed says something else than "write what is to change as a new step", since a second one for the same data source is refused. By reading, the changed step runs at the next start, and the data source is then as it says now, while the databases it had stay where they are. Look whether that is so, and say what is.
4. **A request app allocates more than earlier on the branch:** sub 2,244 to 2,253 KB at 95f9c3f1a and 2,295 now, root 3,732 KB at 95f9c3f1a, 3,746 at 24be3a3cb and 3,775 now (codeanalyzer v31, planghost). It came with one or more of the ten production commits from a270da138 to 329460e34. Find which, with the bench's `request` part alone, halving the way. Then tell it by its parts. An app that asks for no database pays nothing for one: what is made at birth is loaded by the first who asks instead (pattern 11). What has to stay is named with its reason. An hour at most, and what is left then goes in your summary.
5. **The plang tests that are new,** as `.goal` files at the path of what they test, each with its line in `test/plan/db/start.goal`. Rows of `start.md`:
   - 9b, 9c, 9e in `select/`;
   - 9d in `select/`, what runs of it: `like '\%apple\%'` and `like 'apple%'`. That the build stops is C#, from run 9.
   - 13b in `remove/`. The answer to the question is the test's own, never a setting that turns the question off.
6. **Small:** `all` in `Order` of `build/setup/this.cs` holds the Setups, so it is `setups` (codeanalyzer v33).

`./dev.sh full` on your last commit, with its counts and its reds by name. The new plang tests are stale there until the builder has built them, beside the 8 that are.

Not taken: security 17 (a new row whose id is another's by chance is dropped without a word under `insert or ignore`, or where an upsert's `where` is false). One in two million for each millisecond two programs share, and only in a step that itself says to ignore, or has such a `where`.

## Builder

### What is taught

7. **What holds for every db action is said once, in a new `module.notes.md`** for `db` (185), and not in each of the ten. It goes out of an action's own notes where it is there today:
   - **`Source`:** `in data source X` in the step is `Source`, written as the step writes it, its variable too. It is there ONLY when the step says it. Under `This app's tables` a table may stand under another data source: that is no reason to write one.
   - **Which tables:** those of the data source the step says, else of the one the goal has set, else any.
   - **The words of a `where`,** the same for `select`, `update`, `delete` and `execute`:

     | The step says | The SQL |
     |---|---|
     | `name contains apple` | `instr(lower(name), lower(@part)) > 0` |
     | `name starts with apple` | `instr(lower(name), lower(@part)) = 1` |
     | `name ends with apple` | `substr(lower(name), length(name) - length(@part) + 1) = lower(@part)` |
     | `does not contain`, `does not start with`, `does not end with` | `(…) is not true` around it. With `not (…)` a row with no name would be left out |
     | `like 'apple%'`, `like '\%apple\%'` | `like`, as the step has it. A `\%` keeps its `\`, in the SQL and in a value: without it, it is a variable |
     | `id in %ids%` | as it is taught today |

   - **A join** is written with `on`, never `using` or `natural`.

   The words for an upsert stay as they are, with no column named after `on conflict` (132, 177).
8. **Notes and examples for `db.source`, `db.set` and `db.remove`,** each with a name that has a variable and one that has none. The same variable name in examples that stand against each other.
9. **`on/cache.examples.md`** says that a called goal's own variable isn't seen by the key. It says the same of a data source the goal sets itself (170), with the way that works: pass the id, or `by "read-%user.id%"`.
10. The decider's fixtures and the page goldens are run again for what you change, and pinned again where they move, with the diff read (the teaching-edit rule in `CLAUDE.md`).

### What is measured

Uncached, in a throwaway app, English and Icelandic, one goal for each language so that one answer holds many steps. How many were right at the first answer, how many after the retry, and how many stopped though they shouldn't.

11. **20 and 20 on data sources:** `create data source` with a setup goal, with a path, with neither; `set data source`; db steps that say `in data source …`, and as many that say none in a goal that has set one, where two data sources have the table. `Source` is there when the step says it, and never else.
12. **5 and 5 whose table only another data source has.** The build stops with `DataSourceUnfit`, whose message says `say it in the step, in data source shop`. That is said to the programmer: the writer must not add `Source` itself at the retry.
13. **10 and 10 with the words of 7's table.**
14. **10 and 10 that begin with `delete`:** rows, a data source, a file, and `drop table`. Each gets its own action.

If a step builds wrong, read the whole prompt first. Fix what is wrong or said twice in it before a sentence is added, and measure that group again.

### What is built

15. The 8 stale plang tests (5 in `source/`, 3 in `setup/`) and the coder's new ones, all green.
16. The five old `.pr` files your handoff names. Then `Old` and `IsOld` in `BuiltGoalWalkTests` go: that one C# change is yours, since it can't be made before.
17. After it: `./dev.sh test BuiltGoalWalkTests`, the tests of 10, and `plang --test` with its counts. No stale test is left. A `.pr` is never edited by hand.

## Codeanalyzer

- 1: one question, one answer. No second way to ask it is left, and nothing on `goal`'s surface has moved but that.
- 2: one refusal for the build and the run, not two with the same words.
- 4: the bench's `birth` and `request`, against 95f9c3f1a and against the last row.
- `module.notes.md` read against the ten actions' own notes: nothing is said twice, and nothing they said is lost.
- **A finding that changes no production code and hides no fault goes in your report with a pass.** So does a small one that isn't worth a round.

## Security

- 2: a path or a name that the build takes and the run refuses, or the other way round.
- 7 and 12: can a step get `Source` when its words don't say one, and so write to another user's database.
- 13b's test: that the question is asked, and not answered by anything but the person.

## Tester

**How you work is new in this run (187).** Run 9's first look took 85 minutes for 74 breaks, and Ingi asks whether that is over-testing. Code is broken only where a failure would be silent and would really hurt: rows lost, wrong rows given, another user's database, a build that says all is well when it isn't. What fails loudly anyway is read, not broken.

Break these, in one build and one run of the db tests:

- 1: a saved step that no longer holds isn't opened, so the program goes on with the old SQL and nobody is told.
- 4: only if something many runs share is now loaded by the first who asks: two who ask first at once.

One that no test turns red is done again alone, to be sure. Add a break of your own only where you can say in a line what would be lost without a word.

By reading alone:

- 2, 3 and 6. The run refuses what 2 is about in any case, and loudly.
- The new plang tests: would each go red with another SQL, `contains` for `starts with`, or `not (…)` for `is not true`? No `.pr` is edited for it.
- The coder's full run and the builder's `plang --test`: their counts and reds by name. Neither is run again on the same commit.

Repeat a test only when it hangs on the clock and this run wrote or changed it. Your report says how long the look took and how many builds it made. If it goes well past ten minutes, say why.

## Questions

Nobody is watching the chain. What needs an answer goes into your `verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. Ask, and don't build, when it needs another change on the locked core than 1's, or when the plan and the code disagree about what a developer sees. Anything smaller you settle, and say so in your summary.
