Step text: `select * from users where id=%id%, return 1, write to %user%`
Formal: `db.select(Sql="select * from users where id = @id limit 1", Value={"id": "%id%"}, One=true)` — the trailing `write to %user%` is its own action.

Step text: `select name, price from products order by price, write to %products%`
Formal: `db.select(Sql="select name, price from products order by price")` — no value in the SQL: no Value.

Step text: `get all orders from the database where the amount is larger than 100, write to %orders%`
Formal: `db.select(Sql="select * from orders where amount > @amount", Value={"amount": 100})`

Step text: `select * from articles where title contains %word%, write to %found%`
Formal: `db.select(Sql="select * from articles where instr(lower(title), lower(@word)) > 0", Value={"word": "%word%"})`

Step text: `select * from orders where id in %chosen%, write to %orders%`
Formal: `db.select(Sql="select * from orders where id in (select value from json_each(@chosen))", Value={"chosen": "%chosen%"})` — a list is one value.
