# db-stage1, run 4: for the builder

A new module, `db`, with three actions. The teaching is in `os/system/modules/db/`.

| Action | Said as | Must hold in the .pr |
|---|---|---|
| `db.create(Sql, Value?)` | `create table users, columns: name(text, not null), created(datetime, default now)` | `id integer primary key` is the first column; plang's type words (`text`, `number`, `bool`, `datetime`); no `if not exists` |
| `db.insert(Sql, Value)` | `insert into users, name=%name%, write to %id%` | the SQL names `id` with `@id`; `Value` has no `id`; `write to` is a `variable.set` of its own |
| `db.select(Sql, Value?, One)` | `select * from users where id=%id%, return 1, write to %user%` | `One=true` only for `return 1`, and then the SQL ends with `limit 1`; `contains` is `instr(lower(name), lower(@part)) > 0`; `in %ids%` is `in (select value from json_each(@ids))` |

`Sql` is `[Implied]` in all three, so the build takes SQL the step gave in other words.

In all three: no `%variable%` in `Sql` (the run refuses it, `SqlVariable`); every value is `@name` in the SQL and a key in `Value`.

What the run says when it was built wrong: `SqlVariable`, `SqlIdMissing` (no `@id` in an insert),
`SqlValueMissing` (an `@name` with no value), `TableIdMissing`, `CreateOutsideSetup`, `SqlRefused`. The build checks none of this yet (run 6).

## To build, nine tests

`test/plan/db/module/db/`: `insert/TheIdAndTheRowComeBack`, `insert/TypesComeBack`, `insert/AStatementInAValue`,
`select/CountIsANumber`, `select/NoRowIsEmpty`, `select/ContainsInWords`, `select/InAList`, and the two new ones
`setup/SetupAlone` and `setting/EachSaveWaits`. Each is an `X.test.goal` and a folder `x/` with `Setup.goal`, `Start.goal`
(and `Again.goal` in `setupalone`). `test/plan/db/start.goal` has two new lines.

`setupalone`'s `Setup` writes `note.txt` in its folder, and the test deletes it at the end. If a run stops on the way the
file stays there; it isn't to be committed.

`select/WordsBecomeSql` waits for run 6. Say how many steps built right the first time.
