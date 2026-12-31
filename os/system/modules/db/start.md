# db

The program's database: make its tables and change them, add, change and delete rows, one or a whole list at once, and find rows with SQL or with words that mean it. It is SQLite, with nothing to install.

```plang
Setup
- create table users, columns: name(text, not null)
```

```plang
Start
- insert into users, name="Anna", write to %id%
- select * from users where id=%id%, return 1, write to %user%
```

The page, with a database for each user and what surprises people: [databases](../../../../doc/databases.md).
