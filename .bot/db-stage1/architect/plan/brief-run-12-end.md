# Brief for the end of run 12: a step that asks for a transaction stops the build

Run 12 stopped with the builder's question (v17): four ways to ask for a transaction build, and each row is saved by itself with no word. The answer is **yes, the build stops, until stage 3 brings transactions** (198). By teaching, and not by a list of words in code: a step asks in any language, and only the llm reads that. What refuses is already there, since no action's SQL may begin or end a transaction.

The chain is coder, builder, codeanalyzer. Points 1 and 2 of `brief-run-12.md` are done, and so are its 4 and 6 (b0b0e4f66, 4c7b3531e, 6cdf4281c). Nobody merges into runtime2. An hour at most, and nothing else is taken.

## Coder

1. **The refusal says what is so,** at build and in a run, for SQL that would begin or end a transaction (or a savepoint). Today: `The SQL would begin or end a transaction, and execute may not do that.` It should tell the programmer that plang has no transactions yet, that each step is saved by itself, and to take it out of the step. The key stays `SqlRefused`.
2. **A `/` or a `%` beside a data source's name makes it a piece of another one** (193): `in data source shop/main` doesn't say `shop`, and `line=%data%` doesn't say `data`. The name itself still ends beside a space, a comma, a quote, a full stop or the end of the step. Two refusals more in `ADataSourceTheStepDoesntSay_StopsTheBuild`.
3. `./dev.sh full` on your last commit. A language written with no spaces is left as it is.

## Builder

4. **The teaching.** A step that asks for a transaction, alone or beside other work, in any language, holds `db.execute(Sql="begin transaction")` first, and then its own actions. Words are yours; where it goes:
   - `execute.examples.md`: the step `begin transaction`, so that the decider sees that such a step is db's.
   - `module.notes.md` of `db`: that it holds for each db action, that the words are never left out, and that a refusal which says that there are no transactions is the programmer's: the step is answered as before.
   - Nothing in it says that transactions work. When stage 3 brings `db.begin`, the same lines point there.
5. **Measure** run 12's six steps again, five builds each: each has to stop the build, and what the programmer reads at the end says that there are no transactions yet. Then what may not change: ten ordinary inserts, updates and deletes, five in each language, of which none is refused, and among them a table called `transactions` and an Icelandic one called `færslur`.
6. **If `insert … in a transaction` can't be taught within the hour,** say so with the numbers and pass. `doc/databases.md` says that there are none, no page shows those words, and it goes in the backlog. `begin transaction`, in both languages and with `on data`, has to stop: v0.1 has that step.
7. The decider fixtures and page goldens the edit moves.

## codeanalyzer

8. All of run 12 (b0b0e4f66 and on) and this. No bench.
