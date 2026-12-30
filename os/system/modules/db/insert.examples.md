Step text: `insert into users, name=%name%, email=%email%, write to %id%`
Formal: `db.insert(Sql="insert into users(id, name, email) values (@id, @name, @email)", Value={"name": "%name%", "email": "%email%"})` — `@id` is in the SQL and not in Value: plang makes it. The trailing `write to %id%` is its own action.

Step text: `insert into products, name="Chair", price=3.5, sold=false`
Formal: `db.insert(Sql="insert into products(id, name, price, sold) values (@id, @name, @price, @sold)", Value={"name": "Chair", "price": 3.5, "sold": false})`

Step text: `insert %products% into products, name=title, price, store=%store.id%, write to %ids%`
Formal: `db.insert(Sql="insert into products(id, name, price, store) values (@id, @name, @price, @store)", Row=%products%, Field={"name": "title", "price": "price"}, Value={"store": "%store.id%"})` — `title` and `price` are each row's own; the store is the same for all.

Step text: `insert %form% into users, only name, email`
Formal: `db.insert(Sql="insert into users(id, name, email) values (@id, @name, @email)", Row=%form%, Field={"name": "name", "email": "email"})`
