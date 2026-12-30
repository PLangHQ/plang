Step text: `execute sql "insert into archive (name) select name from users", write to %moved%`
Formal: `db.execute(Sql="insert into archive(id, name) select snowflake(), name from users")` — each copied row gets an id of its own; the trailing `write to %moved%` is its own action.

Step text: `copy name and email of all users older than %age% into the table archive`
Formal: `db.execute(Sql="insert into archive(id, name, email) select snowflake(), name, email from users where age > @age", Value={"age": "%age%"})`

Step text: `execute sql "delete from log where day < '2026-01-01'"`
Formal: `db.execute(Sql="delete from log where day < '2026-01-01'")`
