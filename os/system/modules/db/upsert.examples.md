Step text: `insert or update users, email=%email%, name=%name%, write to %id%`
Formal: `db.upsert(Sql="insert into users(id, email, name) values (@id, @email, @name) on conflict do update set email=excluded.email, name=excluded.name returning id", Value={"email": "%email%", "name": "%name%"})` — the trailing `write to %id%` is its own action.

Step text: `insert or replace %products% into products, sku, name=title`
Formal: `db.upsert(Sql="insert into products(id, sku, name) values (@id, @sku, @name) on conflict do update set sku=excluded.sku, name=excluded.name returning id", Row=%products%, Field={"sku": "sku", "name": "title"})`
