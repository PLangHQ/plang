# Run 2 of stage 1: SQLite gives rows, fast

For everyone in the chain: coder, codeanalyzer, security and tester. The branch isn't finished after this run, so nothing is merged and docs isn't in it. There is no builder's part, since no action is built.

**Read first:** `start.md` beside this file, "Stage 1", in particular "Fast", the rows that are read when somebody asks, and "What SQL can do on its own". The decisions are in `../summary.md`; new since run 1 are 96 to 102.

This run ends where an action would begin: C# hands SQLite a statement, its values and its list, and gets a `table` whose rows are read when they're asked for. `Setup`, the data sources and the actions are run 3. Build only what is here.

**Speed, overhead and memory are the point of this run** (Ingi: "Make sure coder thinks about speed, overhead, memory. Fast fast fast").

## Coder

In this order, since each stands on the one before:

1. **A connection has one holder.** What `Take` hands out is a thing of its own each time, and is dead once it's disposed. Today a connection that is disposed twice can be held by two, and one of them can run a statement under the other's list (security, run 1). A check in the pool isn't enough. A test seen red first.
2. **A database in a file.** It's handed the place that `path.Authorize` answered and is opened as plang's own store is (`PLang/app/store/sqlite/this.cs`), in the same fast journal mode, with everything that run 1 shuts out. Which file it is comes in run 3.
3. **Measure before you make it faster.** The part `db` in `Tools/Bench/run.sh`, each number beside the same work done by SQLite alone in the same process: an insert, a select of one row by its id, 10,000 inserts in a loop, and 100,000 rows, the first and all; time and bytes, and what the rows weigh once read. Record the row with statements prepared each time, as run 1 left it.
4. **Values in and out.** Each `@name` in the SQL gets its value as a value, never as text in the SQL. A column's declared type says which plang type comes back: a number, a yes/no, a datetime, a text, bytes, empty.
5. **Statements are kept,** by SQL and by the action's list. Each has its own list in force when it's prepared and before every read. When it has run it's reset and its parameters cleared, so it holds no value and no old view of the database. One whose rows are still being read is never handed out again.
6. **Rows are read when they're asked for** (100). The rows a `list` holds have a class of their own inside it, `Held` (`PLang/app/type/item/list/this.Held.cs`), and everything in `list` goes through it. One that is filled as it's asked makes all of `list` right at once, so `table` stays one class, and nothing on `list` is overridden for it. That replaces the way in your summary of run 1. If it doesn't hold when you get into it, ask, with what you found.
   - Asked for a position, it reads that far. Asked for all or for how many, it reads the rest. Walked, it gives each row as it comes.
   - `is empty` and `if %order%` ask for the first row, never for the count.
   - A row that has been read is kept. Two that ask at once share the one reading.
   - The rest is read before the same connection changes anything, and before it goes back. An error on the way is kept, and thrown to whoever asks for those rows as an `AppException` that carries it.
7. **Rows that share their columns' names and positions** (102; Ingi: "Yes"). The `dict` constructor that takes entries and where each one stands goes from `private` to `internal`, and only the rows inside a table are made with it. It doesn't check that the two fit, so its summary says that its maker does. The table itself is born through its type's `Create`, once for each select, so an event on a table's birth runs. Its rows aren't born one by one. The csv reader makes its rows the same way, straight from what it reads, without a list of all the cells first.
8. **A running statement can be stopped,** by a time limit and by a cancel, and the next one on that connection works. By SQLite's documentation an interrupt stops everything open on the connection, so also a select that is half read, and the progress handler stops only the one that is running. Try it.
9. **One writer at a time,** and the others wait without holding a thread.
10. **Measure again,** the same numbers, and `where` on a table of 20,000 rows, which took 57 MB in run 1. In your summary: each number before and after, what plang adds to SQLite alone, where most of it goes, and what you chose not to make faster and why.

**Tests:** in C#, for each point above. Rows 19e and 19f in the plan are this run's. A bound on bytes lies between the two states it tells apart, never at "measured and a little more". The two gaps the tester left are closed here: the error keys `SqlInvalid`, `ValueRefused`, `DatabaseBusy` and `SqlEmpty`, and the pragmas that `query` may read, so that one added to the list turns a test red.

The stubs in `PLang.Tests/Modules/App/Modules/db/` need an action and stay red, `SelectReadingTests` too. Don't write half of one so that it turns green.

`surface_golden.txt` shouldn't move. If it does, stop and ask.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name.

## Codeanalyzer

- Run the bench's part `db` and compare it with the row the coder recorded first. Birth and request too, since `list` and `dict` are on their path.
- Follow each row and each value from SQLite to the variable. What is made twice, copied, walked or kept without being asked for is a finding.
- Whether any member of `list` still reads its rows some other way than through `Held`.

## Security

- A connection with two holders, from two threads.
- A statement is kept now. Try to get one to run under another action's list, to give a value from the run before, and to hold an old view of the database.
- An open answer: another action's statement on the same connection between two of its reads.
- The file: opened through the gate, never made by a read, and looked at again right before SQLite opens it.

## Tester

Break each point above in turn and see a test go red. Don't repeat the coder's full run on the same commit.

## Questions

Nobody is watching the chain. What needs an answer goes into your `verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. Ask, and don't build, when it would need a new member on anything in the locked core beyond 98 and 102, or when the plan and the code disagree about what a developer sees. Anything smaller you settle, and say so in your summary.
