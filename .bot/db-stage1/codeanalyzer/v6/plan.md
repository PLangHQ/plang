# v6: db-stage1 run 2 (SQLite gives rows, fast)

Judged `db0804d65`, diff from `6e53fd5b3` (run 2's brief). Per `architect/plan/brief-run-2.md`:

1. Read the new and changed production files; OBP, simplification, readability, behaviour.
2. Bench: db, birth and request; compare with the coder's rows.
3. Follow each row and value from SQLite to the variable: what is made twice, copied, walked or kept.
4. Whether any member of `list` reads rows other than through `Held`.
5. Probe suspects with a throwaway C# test, deleted after.

Mutations are the tester's in this run.
