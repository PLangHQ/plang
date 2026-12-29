# Run 1 of stage 1: the table type, and SQLite opened with its list

For everyone in the chain: coder, builder, codeanalyzer, security and tester. The branch isn't finished after this run, so nothing is merged and docs isn't in it.

**Read first:** `start.md` beside this file, "What the developer sees" and "Stage 1". The decisions are in `../summary.md`, and its table "Replaced" says what no longer holds. What tests what is in `../../test-designer/test-plan.md`.

Runs 2 and 3 stand on this one, so it's reviewed before they start. Build only what is here.

## Coder

**1. SQLite, opened with its list.** First, since nobody has run SQLite's authorizer from C# yet. If it can't be done as the plan says, stop and ask (see "Questions").

- The class for SQLite under `module/db/code/`, as "Each database is one class" says: it opens a connection, sets the action's list before every prepare, runs a statement, and closes. The rest of its answers come in runs 2 and 3.
- Everything under "What SQL can do on its own" that belongs to the connection: the list refuses everything in the pool, the callback is kept alive as long as the connection is open, no extensions, `defensive` on, `trusted_schema` off, no attached databases, foreign keys on, and the limits.
- Green after this run, in `SqlAllowListTests`: `OneConnection_AfterACreate_ADropUnderSelectAndAnAttach_AreRefused`, `SqlPreparedUnderCreate_AskedForUnderQuery_IsRefused` and `AConnectionInThePool_RefusesEveryStatement`.
- The other tests there need an action, `Setup` or the build's check. They stay red. Don't write half of one so that it turns green.

**2. The `table` type,** decisions 75 and 76: a kind of `list`; a dot is a column; `!count`, `!first`, `!last`, `!random`, `!all` and `!column` are its own.

- Green after this run: `TableTypeTests` whole, and `test/plan/db/app/type/table/ACsvToo`.
- `.Rows` and `.Headers` go, with everything that uses them, `KeptFileTests` and `TypedReaderRoundTripTests` included. What a table writes in plang's own format doesn't change.
- `equal-and-empty` came in from runtime2 just before this run. A table with no rows is empty, whatever columns it has, and that stays true as a kind of list. Every assert is `assert.compare` now.
- `surface_golden.txt` holds the table. Re-pin it with decisions 75 and 76 named, and only the lines about `table`. If a line about another locked type moves, stop and ask.
- In run 2 a select's rows are read one at a time, when somebody asks for them. Don't build that now. Write in your summary how a row that isn't read yet would come in through `list` as you leave it (`_held`, `CountRaw`, `Items`, `At`), and whether anything in `list` would have to open for it. That decides how run 2 is written.

**The tests:** a stub (`Assert.Fail`) keeps its name and its comment, and you write its body so that it checks everything the comment says. None is removed, renamed or made weaker. If a comment is wrong, ask.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name. The rows of runs 2 and 3 are red, and are listed as that.

## Builder

`test/plan/db/app/type/table/ACsvToo.test.goal`, and nothing else in `test/plan/db/`: the other rows need actions that aren't there yet. If the writer doesn't know `!first` or `!column.list` on a table, that is taught where the `table` type is described. Read the whole prompt before you add a sentence.

## Codeanalyzer, security and tester

- **Codeanalyzer:** the files the run touched, whole. In particular whether a list step anywhere asks if it was handed a table: that is the table's to answer, by being a list.
- **Security:** the connection and its list, against your own conditions (decision 64 and "What SQL can do on its own"). Try to get past the list from C#.
- **Tester:** read each body the coder wrote against the comment above it. A body that checks less than its comment says is a fail. Don't repeat the coder's full run on the same commit.

## Questions

Nobody is watching the chain. What needs an answer goes into your `verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. The chain stops, and I answer.

Ask, and don't build, when it would need a new member on anything in the locked core (`list` and `call` are in it), or when the plan and the code disagree about what a developer sees. Anything smaller you settle, and say so in your summary.
