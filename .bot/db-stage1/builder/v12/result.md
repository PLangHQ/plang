# Run 6, the builder's part

Built at d927ab1ce (planghost), keys already saved in this container's `test/.data`: the first build ran, no
`SettingSignatureInvalid`.

## Measure: 20 English and 20 Icelandic selects, uncached
Throwaway app (removed): six tables in Setup, one goal per language, so one writer answer for each 20 steps. A table
in the singular, a comparison in words, a column under another word (cost, wage, writer, make, buyer, mail, type).

| | right at the first answer | after the retry | stopped, shouldn't have |
|---|---|---|---|
| English | 20 | no retry | 0 |
| Icelandic | 20 | no retry | 0 |

Judged by reading each step's SQL and Value, not by running them on rows. Every SQL was the same in both languages but
for one @name. Warnings 14 to 16: none.

## test/
- `select/WordsBecomeSql`: built, green.
- `insert/ListAndForm`: `write to %ids%` + `%ids.count%` equals 3, `write to %id%` + greater than `%user.id%`
  (ids are time numbers, not 1, 2, 3). Green.
- The 49 goals in folders with a db step, rebuilt with cache=skip: all saved, 124 goal steps with a db action, no error. Two retries:
  a `select ... return 1` that left out the 1, and a `list.query` step that left out `write to %big%`.
- Warnings 14 to 16: none. The only warnings are two "Unsure ... variable.set" from the decider.
- Code is as before in every .pr, apart from `table`, warnings' scores, property order and ListAndForm's new steps.
- `plang --test`: 582, 573 pass, 0 fail, 8 stale (setup/ and source/ tests with UserTables, later runs), 1 skipped.
- No teaching changed, so no fixture was re-run.

## Against point 19
select, insert (all columns `["*"]`, some named), update, delete, upsert, count(`[]`), insert ... select: as the
table says. `pragma table_info` has no `table`. No test has a foreign key delete.

## One point unmet, the coder's: 22
`drop table old_users` (test/plan/db/module/db/setup/columnschange/.build/setup.pr, step 6, `db.drop`) has
`"table": {"old_users": {"delete": ["*"]}}`. Point 22: create, alter and drop say nothing there.
`PLang/app/module/db/source/this.Build.cs`, `Build`: `table` is written for any action whose SQL touches one.
SQLite reports a drop as a delete of the table's rows; create and alter report nothing, so only drop shows. Likely
fix: don't write it for an `ISetup` action. A C# test beside the `ThePr_Of...` ones would hold it. A saved `drop`
.pr must then be built again.

Seen, not changed: `update users, set name="Carl" where id=1` puts `1` into the SQL (as it did before this run),
though the teaching says a value goes as `@name`.
