# Run 7, the end: the two things that waited for an answer

For everyone in the chain: coder, codeanalyzer, security and tester. Run 7 stopped at 24be478b6 (production e3472c457) with a question. What `brief-run-7.md` says still holds; this is what is left of it. No builder, no merge, no docs.

## The answers

**The cached call whose goal picks its own database** (codeanalyzer v23): nothing is built for it in this run.

```plang
Start
- call Read, cache 5 minutes, write to %answer%

Read
- set data source users/%user.id%
- select one product from orders, write to %seen%
```

- Nothing in it is the database's own. A goal that has `read users/%user.id%.json`, or `where user_id=%user.id%`, gives the second user the first one's answer in the same way, and did before this branch. Not keeping the answer when a data source was used would close one of the three, at a walk of the call stack for each step on a user's database, and the developer would have a `cache` that caches nothing and says nothing.
- The cause is that the key holds what a call passes, and not what its goal reads by itself. The teaching says so (`on/cache.examples.md`: "A called goal that uses a variable it isn't passed isn't seen by the key").
- Putting every variable the goal names in the key isn't the way as it stands: `EachGoalHasItsAnswer` calls a goal that reads `%count%` and changes it, and expects the kept answer the second time. Which variables a goal needs from outside has to be known first. That changes what `cache` on a call means, so it goes to Ingi, for a small branch of its own that covers files, SQL and data sources alike.
- What e3472c457 does stays: the key holds the data source the action says, or the one that holds where it stands, for a call too (168).

**A database whose file is gone or another one's while the program runs** (security 11): decided, 169, and built now.

## Coder

Tests first, each seen red.

1. **No write answers success and is lost.** Before a statement that writes runs on a file, SQLite is asked whether the file it has open is still the one at that name. It knows: `sqlite3_file_control(db, "main", SQLITE_FCNTL_HAS_MOVED = 20, &int)`. Run on our 3.53.3 on Linux by the architect: 0 while it's there, 1 when the folder is deleted, and 1 when another file is put in its place (a backup copied back), where asking whether a file is there would say yes. About 1.5 us a time through Python's ctypes. `SQLitePCLRaw.core` 2.1.13 has no method for it, so it takes one import of our own from the same library. If that doesn't go well, ask only whether the file is there, and say in your summary that a replaced file isn't seen.
   - What happens then is what a restart would do:

   | The database | Its file is gone | Another file is there |
   |---|---|---|
   | one with a setup goal (`users/%user.id%`) | made anew, set up, and the row is in it | opened, set up where its marks say it isn't, and the row is in it |
   | the program's own, `data` | the step stops with `DatabaseMissing`: its tables are made by `Setup`, which runs when the program starts, and the message says to start it again. No empty file is left behind | opened, and the row is in it |
   | somebody else's (no setup goal) | the step stops with `DatabaseMissing`, as when it was never there | opened, and the row is in it |

   - Steps that are on the old one at that moment end on it, and nobody who comes after them gets it.
   - Only a write asks. A read may answer the old rows until a write comes or the database is closed. Say in your summary what it would add to a select by id if reads asked too.
   - Tests: each cell of the table, the row read back by a new app on the same folder; two steps side by side when the file goes; many rows in one statement.
2. **`Part` lets its error through** (codeanalyzer v23, finding 1): a key that can't say which database the action is on is no key. `Fingerprint` answers the error, and the step stops with the one it would have stopped with. `on error` on that step still catches it.
3. **`frame.SetItem(source!)`** at `source/list/this.cs:177` sends null on purpose, and the `!` says there is none (v23, small). Say what is meant.
4. **`scratchdb/` can go**, Ingi has said yes (2026-12-30). Stand outside it when you delete it: Claude Code asks for a yes when the shell stands inside, and nobody is there to give one. Don't open it or copy from it. If the delete is refused, leave it and say so. Then `NoBuiltGoalIsRefused` is green. Your next throwaway app goes in `/workspace/plang/scratch/`, deleted before the full run.

Your five points for the architect (v23's summary): A is number 1 here. B stands as built. 1 to 3 stand as you have them: the data source a step wrote in lies on its frames, a retry works the name out again, and a `Setup` step whose data source has a variable has its mark in the store, so it runs once for the app.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name.

## Codeanalyzer

- The bench's part `db`: what the question costs an insert on `data` and on `users/5`, and that a select hasn't moved.
- What a cached step's key costs now that it walks the stack, for a step that uses no database (you left it unmeasured in v23).
- Your finding 2 (which data source an action says is worked out twice) needs the core's property to answer it, so it stays, and is in the backlog. Finding 3 stands: when a second module needs a line in `Fingerprint`, the module says it for itself.

## Security

- Finding 10 on e3472c457, and number 2 here.
- Number 1: a file put in the place of a user's while the program runs is somebody else's file, so what 18 to 20 and 32 say of one holds for it: a link, another database's file, triggers and views.
- The cached call above is known and goes to Ingi. It isn't a reason to fail this run.

## Tester

You haven't been in run 7 yet: your part in `brief-run-7.md` stands, for all of its numbered points, and the four numbers here.

## Questions

As in `brief-run-7.md`: `verdict.json`, status `question`, the choices and which you'd take.
