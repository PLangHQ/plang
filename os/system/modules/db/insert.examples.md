Step text: `insert into users, name=%name%, email=%email%, write to %id%`
Formal: `db.insert(Sql="insert into users(id, name, email) values (@id, @name, @email)", Value={"name": "%name%", "email": "%email%"})` — `@id` is in the SQL and not in Value: plang makes it. The trailing `write to %id%` is its own action.

Step text: `insert into products, name="Chair", price=3.5, sold=false`
Formal: `db.insert(Sql="insert into products(id, name, price, sold) values (@id, @name, @price, @sold)", Value={"name": "Chair", "price": 3.5, "sold": false})`
