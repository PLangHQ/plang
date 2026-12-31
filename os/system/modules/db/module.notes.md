- Each name in the SQL is taken from `This app's tables`: `user` is `users` when that is the table, `age` the column that holds it. A column that nothing there fits is written as the step says it, NEVER made up and never another in its place.
- `in data source X` in the step is `Source`, written as the step writes it, its variable too (`in data source shop` is `Source="shop"`). `Source` is there ONLY when the step says it. Under `This app's tables` a table may stand under another data source: that is no reason to write one. A refusal that says `say it in the step` is for the programmer: NEVER add `Source` to meet it, answer the step as before.
- A step that asks for a transaction, alone or beside other work, in any language, holds `db.execute(Sql="begin transaction")` first, then its own actions. The words that ask for it are NEVER left out. A refusal that says `There are no transactions yet` is for the programmer: answer the step as before, `begin transaction` included, also when the same refusal says that `db.execute` isn't one of the step's actions.
- The tables are those of the data source the step says, else of the one the goal has set, else any.
- A join is written with `on`, NEVER `using` or `natural`.
- The words of a `where`, the same for a select, an update, a delete and `execute`, in any language. What a word stands against is a value like any other: `@part`, in `Value`.

| The step says | The SQL |
|---|---|
| `name contains apple` | `instr(lower(name), lower(@part)) > 0`, never `like`: a `%` in what is looked for is only a `%` |
| `name starts with apple` | `instr(lower(name), lower(@part)) = 1` |
| `name ends with apple` | `substr(lower(name), length(name) - length(@part) + 1) = lower(@part)` |
| `does not contain`, `does not start with`, `does not end with` | the same, in `(…) is not true`. NEVER `not (…)`, which leaves out a row with no name |
| `like 'apple%'`, `like '\%apple\%'` | `like`, its pattern as the step has it. A `\%` keeps its `\`, in the SQL and in a value: without it, it is a variable |
| `id in %ids%`, a list | `id in (select value from json_each(@ids))`. The list is one value: never one `@name` for each item, never `in (@ids)` |
