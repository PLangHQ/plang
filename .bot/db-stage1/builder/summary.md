# db-stage1, builder

**Version:** v13 (run 6, after codeanalyzer v18). The measure is in `v12/result.md`, this round in `v13/result.md`.

## What this is
The build checks every db step on the tables `Setup` makes, shows them to the writer, and writes in the `.pr` what a
step touches. The builder's part is to build and measure it.

## What was done
- v12: 20 English + 20 Icelandic selects said in words, 40 of 40 right at the first answer, none stopped, no 14 to 16
  warning. All 49 goals in folders with a db step rebuilt. `ListAndForm` covers `write to %ids%` and `write to %id%`.
  Found: a `drop` got a `table` in its `.pr` (point 22).
- Review: codeanalyzer v18 found the same for `create index`; fixed by the coder in b4a392e26.
- v13: `columnschange`'s Setup rebuilt, its `drop` says nothing. No other `.pr` moves. `plang --test`: 573 pass, 0 fail,
  8 stale (later runs), 1 skipped. No teaching changed. Nothing of the builder's is open.

## Code example
```json
{"name": "Sql", "value": "drop table old_users"}
{"name": "Sql", "value": "select * from users where age > @age", "properties": {"table": {"users": {"read": ["*"]}}}}
```
