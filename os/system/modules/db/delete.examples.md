Step text: `delete from users where id=%id%`
Formal: `db.delete(Sql="delete from users where id = @id", Value={"id": "%id%"})`

Step text: `delete from orders where id in %chosen%, write to %taken%`
Formal: `db.delete(Sql="delete from orders where id in (select value from json_each(@chosen))", Value={"chosen": "%chosen%"})` — the trailing `write to %taken%` is its own action.

Step text: `delete all rows in the table log`
Formal: `db.delete(Sql="delete from log")`
