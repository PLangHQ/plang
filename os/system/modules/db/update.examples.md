Step text: `update users, set name=%name% where id=%id%, write to %changed%`
Formal: `db.update(Sql="update users set name = @name where id = @id", Value={"name": "%name%", "id": "%id%"})` — the trailing `write to %changed%` is its own action.

Step text: `update users, set name="Carl" where id=%id%, it is fine if no row changes`
Formal: `db.update(Sql="update users set name = @name where id = @id", Value={"name": "Carl", "id": "%id%"}, Optional=true)`

Step text: `update products, set sold=true`
Formal: `db.update(Sql="update products set sold = @sold", Value={"sold": true})` — the step has no where, so all rows change.

Step text: `update users with %form% where id=%id%, name=fullName, email`
Formal: `db.update(Sql="update users set name = @name, email = @email where id = @id", Row=%form%, Field={"name": "fullName", "email": "email"}, Value={"id": "%id%"})`
