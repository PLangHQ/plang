Step text: `add column phone to users`
Formal: `db.alter(Sql="alter table users add column phone text")`

Step text: `add column stock(number, not null, default 0) to products`
Formal: `db.alter(Sql="alter table products add column stock number not null default 0")`

Step text: `rename column phone in users to mobile`
Formal: `db.alter(Sql="alter table users rename column phone to mobile")`

Step text: `drop column fax in users`
Formal: `db.alter(Sql="alter table users drop column fax")`
