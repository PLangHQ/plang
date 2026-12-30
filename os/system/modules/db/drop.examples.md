Step text: `drop table old_users`
Formal: `db.drop(Sql="drop table old_users")`

Step text: `drop table old_users, if it is there`
Formal: `db.drop(Sql="drop table if exists old_users")`
