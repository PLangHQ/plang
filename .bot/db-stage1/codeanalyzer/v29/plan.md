# v29: review of run 8 (4636c62b4, against 5eed35698)

1. Passes 1 to 5 over the changed production files, read whole: `Sqlite.cs` (who holds the lock and how long),
   `sqlite/this.cs`, `connection/list`, `medium/`, `id`, `source/list` (Remove), `db/setting`, `actor/permission`.
2. Probe in C# what reading suspects in the new open/close/remove paths (announced, reverted).
3. Deletion test on a few guards.
4. Bench, part `db`, A B against 1e0bf3532; a row for more users than 64 through plang's own door; the cost of the
   memory question at an open.
5. Report, verdict.json, push.
