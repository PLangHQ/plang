Step text: `query "pragma table_info(users)", write to %columns%`
Formal: `db.query(Sql="pragma table_info(users)")` — the trailing `write to %columns%` is its own action.

Step text: `query "explain query plan select * from users where email = 'x'", write to %plan%`
Formal: `db.query(Sql="explain query plan select * from users where email = 'x'")`
