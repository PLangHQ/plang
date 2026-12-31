# v37: run 12 and its end (b0b0e4f66..bda72a611). PASS

Judged `bda72a611`. Scope: the brief's point 8. No bench, as the brief says.

**Patterns:** *a choice belongs on the element* (the act says why it's refused, `allow/act/this.cs:68`), and
*one question, one answer* (the build and the run get the same words from it). No shape smell from `CLAUDE.md` is new
in the diff.

## Checked
- `./dev.sh test`: BuildCheckTests 51, RowWriteTests 72, BuildSourceTests 106, HeldClauseAttemptTests 13, PickListTests 9,
  ConfirmTemplateTests 2, LineTwinTests 1, PickOptionTests 28, TypePageTests 10, all green. ModulePageTests 8, one red,
  the known `ATeachingFileThatCantBeRead…`.
- Mutations, reverted, nothing committed. With the old refusal words 3 build tests and 9 run tests go red. With names
  judged by `Contains` again, 14 go red.
- The gate (v38, `ad015e068`) covers the code; the builder's commit after it is two teaching files and the decider pin.
- `AnIndexIsUsed`'s `setup.pr` holds `db.create` with `create index users_email on users(email)`.
- The builder's measurements I did not repeat.

## Per file
- `goal/step/this.Validate.cs`: CLEAN against 193 as written. Note 1.
- `db/code/sqlite/allow/act/this.cs`, `connection/handle/this.cs`: CLEAN. Note 2.
- `HeldClauseAttemptTests.cs`: CLEAN. The read now waits on the deadline's token, not on 300 ms.
- `db/execute.examples.md`, `db/module.notes.md`: CLEAN. Note 3.

## For the architect, not blocking
1. **The name check still takes a piece of a longer thing** (probed: each of these builds).
   - `in data source shop-old`, answered `Source="shop"`.
   - `in data source shop.old`, answered `Source="shop"`.
   - `where id=%order.data.id%`, answered `Source="data"`. The doc and the comment say a variable doesn't say `data`;
     that holds only where `data` stands beside the `%`.

   193 names `/` and `%`, and says the name ends beside a full stop, so the coder did what was asked. Each also takes a
   writer that shortens or invents a name, and the check was looser before. A root fix for the third is to ask the parser
   where the step's variables are, and not count a match inside one. For the first two, a `-`, or a `.` followed by a
   letter, would continue the name. Backlog, unless you want it now.
2. `allow/act/this.cs`, `ToString`: the arm `SQLITE_TRANSACTION or SQLITE_SAVEPOINT => "begin or end a transaction"` is
   now unreachable, since `Refusal` answers those codes first and I found nothing else that formats an act. A one-line
   delete.
3. Builder v18: `settu %order% inn í orders, í færslu` stops 3 of 5 with the committed teaching. When it doesn't stop, the
   row is saved by itself; the build prints at most a retry line. That is the brief's point 6 (`doc/databases.md` says
   there are no transactions, the backlog holds the dropped-words entry). Ingi should know it before the merge. The v18
   report's 10/15 mixes in ten builds made, as I read it, with a description edit that was then taken out.

## Verdict: PASS
Run 12 does what both briefs ask, and its tests catch their breaks.
