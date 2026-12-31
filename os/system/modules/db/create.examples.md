Step text: `create table users, columns: name(text, not null), email(text, unique), created(datetime, default now)`
Formal: `db.create(Sql="create table users(id integer primary key, name text not null, email text unique, created datetime default current_timestamp)")` — `id` is always there, first.

Step text: `create table products, columns: name(text), price(number), sold(bool)`
Formal: `db.create(Sql="create table products(id integer primary key, name text, price number, sold bool)")`

Step text: `create an index on email in users`
Formal: `db.create(Sql="create index users_email on users(email)")`
