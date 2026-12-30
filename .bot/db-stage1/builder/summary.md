# db-stage1, builder

**Version:** v12 (run 6, the build knows the tables). Full numbers: `v12/result.md`.

## What this is
The build checks every db step on the tables `Setup` makes, shows them to the writer, and writes in the `.pr` what a
step touches. The builder's part was to build and measure it.

## What was done
- 20 English + 20 Icelandic selects said in words: 40 of 40 right at the first answer, none stopped, no 14 to 16 warning.
- Every goal in `test/` with a db step rebuilt (49 goals, cache=skip). `plang --test`: 573 pass, 0 fail, 8 stale (later
  runs), 1 skipped.
- `insert/ListAndForm` covers `write to %ids%` and `write to %id%`. `select/WordsBecomeSql` is built.
- No teaching changed.

## Open, for the coder
Point 22 is unmet: a `db.drop` gets `"table": {"old_users": {"delete": ["*"]}}` in its `.pr`; it should get none.
`module/db/source/this.Build.cs`, `Build`, writes it for any action. After the fix, rebuild
`test/plan/db/module/db/setup/columnschange/setup` with cache=skip.

## Code example
```plang
- náðu í allt frá user þar sem aldurinn er hærri en 10, skrifaðu í %fullorðnir%
/ db.select(Sql="select * from users where age > @age", Value={age: 10}), variable.set %fullorðnir%
/ .pr: "table": {"users": {"read": ["*"]}}
```
