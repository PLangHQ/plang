# Run 9 of stage 1: the build knows the data sources

C# alone, for everyone in the chain: coder, codeanalyzer, security and tester. The builder isn't in it: the words the llm is taught and the plang tests are run 10 (182). Nothing is merged, and docs and the auditor aren't in it.

**Read first:** `start.md` beside this file, "Data sources", "Setup is written" and "The build's check" under stage 1, and its tests 17 to 18e and 20d. `brief-run-6.md` has what the build does today for `data` alone. The decisions are in `../summary.md`: 62, 143 to 145, 151, 154, 158, 162, 164, and new for this run 176 to 182. Run 8 is read by the architect and stands (810b25ad1); what its reviews left is part C here.

## What the developer sees

```plang
Setup
- create table products, columns: name(text, not null)
- create data source users/%user.id%, setup goal UserTables

UserTables
- create table orders, columns: product(text, not null), amount(number)

AddOrder
- set data source users/%user.id%
- insert into orders, product=%product%, amount=%amount%
- select * from products, write to %products%
```

- `UserTables` is built and checked as `Setup` is. Today a build refuses its `create table`.
- The last step stops the build: `products` isn't in `users/%user.id%`, it's in `data`, and the error says to write `in data source data`.
- A mistake in `create data source` stops the build, with the words the run has for it.
- `where name like '%apple%'` stops the build and says the three ways to write it.

## Coder

Tests first, each seen red. The 18 stubs in `BuildCheckTests` turn green here.

### A. The build and the data sources

1. **The build has a list of its own for each `Setup`** (143): `data`, and what each `create data source` step there says, as its steps stand now, built in this build or saved by the last. It never reads or writes the app's list in the store. The first db step that asks makes it.
2. **One set of refusals, for the build and the run.** What `source.list.Add` refuses today is refused in the build by the same code: a name that is taken or no name, one variable twice, a path or a setup goal with a variable, two whose names could be one, two on one path. And new, in both (178, security 15): **a name with a variable takes no path**, since one path is one database for all the values.
3. **Each has its database in memory:** `data` is what `Setup`'s `create`, `alter` and `drop` steps make, another is what its setup goal's make. Two data sources with one setup goal have the same tables. A build opens no file and makes none, also where a path is given, and asks nobody for a permission to it (20d).
4. **The order:** `Setup`, then the goals its data sources name, then the rest. The setup goal is found as the run finds it, among the goals of this build, or the saved one when the build is told to build only some files. One that isn't there, or isn't built, is said as that and never as bad SQL.
5. **A step in a setup goal is checked on the steps before it there,** as one of `Setup` is on `Setup`'s. `create`, `alter` and `drop` are right as `Setup`'s own steps and as a setup goal's own steps, and nowhere else, also not indented under an `if`.
6. **Which data source a step is on** (181):

| The step | is judged on |
|---|---|
| names one | that one |
| a `set data source` before it in its goal has surely run when it does | that one |
| one may have run (it stands under an `if`), or none is there | any of them |
| is one of `Setup`'s | `data` |
| is one of a setup goal's | each data source that names the goal |

   A `set` in a loop holds inside that item's turn and not after the loop, as the run has it (155).
7. **On any of them:** SQL that fits one is fine. When it fits none the build stops, with the columns or the tables there are, each by its data source's name. When it fits more than one the build warns and names them, and `in data source …` in the step ends the warning. A step on one data source whose SQL fits only another stops with what the run says today (`DataSourceUnfit`).
8. **Saved steps are judged too, on every build** (145): one that no longer fits is built again, and one whose table is now in two warns, though it isn't built again and its `.pr` isn't written.
9. **A data source with no setup goal** (180): plang didn't make its tables, so the build doesn't know them. A step that is on it is checked for all that can be known (it is SQL, one statement, nothing its action may not do), a table or a column the build doesn't know is no error there, and the build warns that it wasn't checked. The `.pr` says nothing of what it touches. It never counts as one that a step in 7 fits.
10. **These stop the build,** each with the key the run has where it has one:

| | |
|---|---|
| `create data source` that isn't a step of `Setup`'s own | `OutsideSetup` |
| a setup goal that isn't there, or is named by a variable | |
| `in data source x` or `set data source x`, and there is no `x` | `DataSourceNotFound` |
| `set data source` in `Setup` or in a setup goal | `SetInSetup` |
| `delete data source` there, of `data`, or of one with no setup goal | `RemoveInSetup`, `RemoveRefused` |
| in a setup goal: a step with no db action in it | |
| in a setup goal: a step on another data source | `SetupOutside` |
| in a setup goal: a variable that isn't, as a whole path, in its data source's name | |

   About the last: a variable that an earlier step there wrote is refused too. Each step runs once, so when a new step is added later, the earlier one doesn't run again and the variable is empty. `write to` in a step is no mistake by itself.
   A goal that two data sources name is judged for both. A step that is right for one and not for the other stops the build, and the error names the other (`%user.id%`, in a goal that `archive` names too).
11. **What the `.pr` says a step touches** (141) is for the data source it is on. Where it may be on more than one, it is what it touches in any of those it fits.
12. **What the writer is shown** (151): the tables of every data source of the app, each under its name as `Setup` has it, `users/%user.id%`. A step can name any of them. With `data` alone the message is as it is today, to the letter. A name goes into the llm's message, so what holds for a table's name there holds for it (`IsShown`).
13. **Fast:** a build with no data source but `data` costs what it did. Say what one with 5 data sources, 30 tables and 100 db steps costs.

### B. Two that SQLite can't say

14. **`like '%apple%'` stops the build** (164): a variable in quotes right after `like`, in a db step's own words, whether it is set or not, also after `not like`. The error has the three ways: `like '\%apple\%'` and `contains apple` for the word, `contains %apple%` for the variable. The writer can't mend it, so it isn't asked: the step stops before the llm is asked for the goal. A variable in quotes anywhere else (`name='%name%'`) is the variable, as now.
15. **A join with `using (…)` or `natural` is refused,** and the error says to write `on` (162), in a `create view` too. It's the SQL's own words that are looked at (`sqlite/sql/this.cs`), never what stands in a text or in quotes.

### C. From run 8

16. **Security 15** is number 2 above. With a test: two users in one file can't come about.
17. **An upsert never changes another's row by a new id** (177, security 16). plang gives the new row an id, and `on conflict do update` takes any unique column, the id too. So where another program's row has that id by chance, that row is changed and nobody is told, while an insert stops. It has to stop with `ValueExists` as the insert does, and change nothing. A step that gives the id itself (`insert or update users, id=%id%, …`) means the row that has it, as now.
    - One way, tried by the architect on SQLite alone: after the row is written, the id it answers is the one plang gave, and `last_insert_rowid()` is another. Only then was no row added. Undone in its transaction, both rows are as they were. An upsert of one row has no transaction of its own today: say what it costs. More than 10 µs, and you find another way or ask.
18. **A row's id is the time and one number** (176): 22 bits that start by chance under 2,097,152 in each new millisecond, then the last one and one more. The ten bits a program takes for itself go. They were the architect's (174), and wrong: two programs that by chance took the same ten would meet once in every 2,048 milliseconds they share, until one is started again. This way the odds are the same for all, about one in two million each time, and there is less code. The class's summary and `RowIdTests` say so.
19. **The databases that are open are a type of their own,** `code/sqlite/list/this.cs` (179; codeanalyzer v29 and v30). It has them by name, the lock, the most there may be, who is to go and how memory is asked: what is `_database`, `_program`, `_most`, `_over`, `_closing`, `_gate`, `Trim`, `Over`, `Free`, `Forget` and `entry` in `Sqlite.cs`. `Sqlite.cs` keeps the actions. A move, and with it:
    - **How many are open is a number that is kept,** not counted each time. Today every database is gone through at each open, under the lock (0.5 ms with 10,000 open, codeanalyzer v30).
    - **When memory is low, one look finds the next ones too.** Today each open looks through all of them under the lock, which with 10,000 open is near half of what a close and an open cost, and everybody who opens waits for it in turn. Let one look find the 64 that were used longest ago and nobody uses. The next to go is taken from those, and is asked again before it's closed: nobody is on it, and nobody has been since.
    - A step on a database that is open pays no more than today.
20. **Small, from the codeanalyzer (v30):** `IsKept: true` in `Leave` goes. In `type/item/setting/this.cs` one test answers whether an option holds members, so `IsComposite` and the other arm go, and the line about `Construct` says what it does. That file is in the locked core: behaviour as it is, and no new member others see.
21. **The refusal of `delete data source`** where there is no setup goal and no path says `'delete file ' deletes its file` with no file in it. No step reaches a file in `.data`, so there it says only that somebody else made it.
22. **The tester's four tests** (v30, findings 1 to 4): one goes for each opened, asked of the answer itself with 1,000 open; a link beside the file, for each of the three; two ids of one counter in one millisecond differ by 1; over the most after a write.

### D. Left from run 6

23. The first read of `%goal.IsCached%` judges the goal's saved steps and opens them again (`goal/this.Item.cs`): a member found by its name, with a flag beside it, while C#'s own `IsCached` answers something else. One question, one answer: a member that is awaited, asks the steps itself, and needs no flag, since a step that is open already isn't opened twice.
24. `Within(action)` in `goal/step/action/list/this.cs` is the action's own member (codeanalyzer v19).
25. "Is this an upsert?" is asked by `ReferenceEquals(write, _database._upsert)` in `sqlite/this.Build.cs`. The writer says itself whether it has to find a row that is there. 17 may want the same.
26. A table with a column named `plang_none` gets no check that an upsert finds its row (codeanalyzer v19). It wants a name no program can have.
27. The tester's three tests, written out in `../../tester/v19/result.md`: `SetupChanged` under `cache=skip`, an upsert by a unique expression, a column type with a line break.
28. No test runs `BuildGoal/Properties.goal`, so its call to `build.table` could go and all stay green (tester v19). One that runs the builder's own goal as far as its message.

**If it is too much for one go,** A and C come first, in that order. What is left of B and D goes in your summary, and the codeanalyzer passes without it.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name. What stays red: the 2 stubs in `SelectReadingTests` (stage 3) and what is in `baseline-failures.txt`. The 8 stale plang tests are run 10's.

## Codeanalyzer

- `source/list/this.cs` is some 460 lines and now a build asks it too. Read it whole: does the build's list share its code, or is there a second one beside it?
- One question, one answer: "which data source is this step on" is asked by the run, by the cache's key (168) and now by the build.
- The bench's part `db`, against the last row. An upsert is new in it (17). Opening one more with 10,000 open, with memory free and with memory low, before and after 19.
- **A finding that changes no production code and hides no fault goes in your report with a pass.** So does a small one that isn't worth a round, as in v30.

## Security

- 2: is there another way for two users to have one file.
- 3 and 9: a downloaded app is built. Does the build open, make or ask for anything outside its own folder because of what its `Setup` says. A setup goal that never ends has the five seconds `Setup` has.
- 9: what a step on a database nobody checked can do in the run that it couldn't before.
- 12: a data source's name in the llm's message.
- 17 and 18: that no row is changed or lost by an id that was there.

## Tester

Break each numbered point in turn and see a test go red. In particular: a `set` under an `if` taken as one that has run; the warning for a table in two that also comes when the step names one; the build's refusals taken out one at a time while the run's stay; the kept number of open databases when one is deleted, when its file is moved, and when a name was only read by; the 64 that were found, one of them used since.

## Questions

Nobody is watching the chain. What needs an answer goes into your `verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. Ask, and don't build, when it needs a new member on the locked core, or when the plan and the code disagree about what a developer sees. Anything smaller you settle, and say so in your summary.
