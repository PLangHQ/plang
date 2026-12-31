Step text: `create data source users/%user.id%, setup goal UserTables`
Formal: `db.source(Name="users/%user.id%", Setup="UserTables")` — a database for each user.

Step text: `create data source shop, setup goal ShopTables`
Formal: `db.source(Name="shop", Setup="ShopTables")`

Step text: `create data source old, path data/old.sqlite`
Formal: `db.source(Name="old", Path="data/old.sqlite")` — somebody else made it, so no setup goal.
