# Run 5 of stage 1: the other actions, and a whole list or a form at once

`update`, `delete`, `upsert`, `query`, `execute`, `alter` and `drop`, and a list or a form in `insert`, `update` and `upsert`, on top of what run 4 built. For everyone in the chain: coder, builder, codeanalyzer, security and tester. The branch isn't finished after this run, so nothing is merged, and docs and the auditor aren't in it.

**Read first:** `start.md` beside this file, "Stage 1". The decisions are in `../summary.md`; new for this run are 130 to 140. Run 4 is read by the architect and stands, and so is the bench (cf5ea908b).

**Not here:** data sources other than `data` (run 7), what the build checks, warns about and shows the writer (run 6), transactions a program begins itself (stage 3). Build only what is here.

What is marked *(Python)* below was run by the architect on SQLite 3.37.2, not on the one plang ships and not through C#. See it yourself before you build on it.

## What the developer sees

```plang
Setup
- create table users, columns: name(text), email(text, unique)
- create table products, columns: name(text), price(number), store(number)
- add column phone to users
- rename column phone in users to mobile
- drop table old_users

Start
- update users, set name=%name% where id=%id%, write to %changed%
- update users, set name=%name% where id=%id%, it is fine if no row changes
- delete from users where id in %ids%, write to %taken%
- insert or update users, email=%email%, name=%name%, write to %id%
- insert %products% into products, name=title, price, store=%store.id%, write to %ids%
- insert %form% into users, only name, email, write to %id%
- update users with %form% where id=%id%, name=fullName
- query "pragma table_info(users)", write to %columns%
- execute sql "insert into archive (name) select name from users", write to %moved%
```

- `update` and `delete` answer how many rows. An `update` that changes none stops with `NoRowsAffected`, unless the step says that's fine. A `delete` that takes none answers 0.
- `insert or update` answers the row's id: a new one, or the one the row already had.
- A list saves all its rows or none, and answers their ids in the rows' order. A form is one row and answers one id.
- A field the step doesn't name goes nowhere.
- `alter` and `drop` run in `Setup` alone, as `create` does. A column that is there already is a warning, and `Setup` goes on.

## Coder

**The actions,** each handing itself on to its data source as run 4's do:

1. `update`, `delete`, `upsert`, `execute`, `alter` and `drop` have `Sql` and `Value`; `query` too. `Sql` is `[Implied]` on all of them (127). What they share (make the database, take a connection, run, mark the step of `Setup`) is written once, and `insert` goes through it too.
2. **What a statement is, is told by the first thing it writes** (135). `delete` may delete, and what a foreign key does along with it is allowed: `on delete cascade` deletes from another table, and `on delete set null` *updates* one, so a list that names only `delete` would refuse a right delete. SQLite names the statement's own table first and the foreign key's after it *(Python)*. An `update … ` under `db.delete` is still refused, since its first write is an update, also when it begins with `with`.

| Action | First write | Answers |
|---|---|---|
| `update` | an update | how many rows |
| `delete` | a delete | how many rows |
| `upsert` | an insert | the row's id |
| `execute` | an insert, an update or a delete | how many rows |
| `query` | none; it reads, and describes a table | a table, as `select` |
| `insert` | an insert, and nothing else it writes itself, as now | the new row's id |

3. **`update`** has `Optional` too, false by default: the step said it's fine if no row changes (138). Without it, no row changed is `NoRowsAffected`. When a list was given and nothing in the SQL reads what is in it (`where id in (@ids)`), the error says that as well, and how it's written.
4. **`upsert`** is one statement: `insert into users(id, email, name) values (@id, @email, @name) on conflict do update set email=excluded.email, name=excluded.name returning id` (132). With no column named after `on conflict`, SQLite takes whichever unique column or key is there already, so the writer needn't know the table's keys. `returning id` gives the id the row has, the old one or the new *(Python, both)*. Two rows that are in the way at once stop it with `ValueExists`. SQL under `upsert` that doesn't answer an id is refused, and the error says how it's written.
5. **`query`** reads what `allow/query.cs` lists. Take `table_list` out of it, and refuse a pragma that is asked of another schema than `main` (security, finding 2). `explain` of a `select` works; of a `delete` it's refused by the same rule as the `delete`.
6. **How many rows** is `connection.Changed`, a plang number. Rows a foreign key took along aren't counted.

**A whole list or a form** (29, 131), in `insert`, `update` and `upsert`:

7. Two properties more: `Row`, the list or the form; and `Field`, a dict from each `@name` to the field of the row it takes its value from. `Value` stays what it is, and holds what is the same for every row. So `insert %products% into products, name=title, price, store=%store.id%` is

```
db.insert(Sql="insert into products(id, name, price, store) values (@id, @name, @price, @store)",
          Row=%products%, Field={"name": "title", "price": "price"}, Value={"store": "%store.id%"})
```

8. A row is asked for its field as `%product.title%` asks, so a field can be a path (`customer.name`), and no code asks which type the row is (105). A field a dict doesn't have is empty; a column a table's row doesn't have is an error, as everywhere. A row that has no fields (a text in the list) stops the step, which says which row it was.
9. A field's name is never put into SQL. The columns are the step's, from the SQL alone.
10. `Row` with no `Field` stops the step: it has to say which fields go in. A name that is in both `Field` and `Value` stops it too.
11. **All of it in one transaction, with one statement prepared once.** A row that fails undoes them all, and the error says which row, by its place. When a required column got nothing (`ValueMissing`), it names the fields that row didn't have, since the database's own words can't be passed on (26). A cancel between two rows undoes them all.
12. The list is opened before the place to write is taken, so nobody waits while a file or an address is read.
13. Each row gets an id of its own, unless `Field` names `id` and the row has one. `insert` and `upsert` answer a list of the ids, in the rows' order, also for a list of one row; a form answers one id. An empty list answers an empty list and writes nothing.
14. `update` with a list answers all the rows it changed. **A row in the list that changes nothing stops it, and nothing is saved,** unless `Optional`: otherwise four of five are saved and nobody hears of the fifth.

**`insert … select`** (133):

15. `@id` is one value, so all the rows would get the same one. The provider gives SQLite a function, `snowflake()`, that makes the next id from the same counter: `insert into archive(id, name) select snowflake(), name from users`. It's registered on each connection as it's opened, not deterministic, and only for SQL that is said directly (`SQLITE_DIRECTONLY`), so no view or trigger in a file somebody gave can call it. It belongs under `execute`, which answers how many rows.

**A list as a value:**

16. **A list nobody reads is refused, each one for itself** (137). Today the check is for the whole statement, so `a in (select value from json_each(@x)) and b in (@y)` passes, finds nothing and says nothing. SQLite names `json_each` once for each time its `value` is read *(Python)*, so: more lists given than times it's read, and the step is refused. That holds for `select`, `query` and `delete`. In `insert`, `update`, `upsert` and `execute` a list can be a column's own value.

**`alter` and `drop`:**

17. Both only as `Setup`'s own step, by the same check `create` has, written once. The error's key is then `OutsideSetup` for all three.
18. **A column that is there already is a warning,** and the step counts as run (16). SQLite stops before it names the table or the column *(Python)*, and the text of its error is never read (26). One way that needs no reading of the SQL: in an empty database in memory, make each of the app's tables with one column of a name nobody has, and run the `alter` there. The column that came tells the table and the name, and then the real table is asked. Take a better way if you have one.
19. **`drop` takes no other table's rows with it** (134). With foreign keys on, SQLite empties the table first, and `on delete cascade` then deletes the rows that point to it, with nothing said *(Python)*. So a `drop` runs with foreign keys off, turned off before its transaction and on again after it, however it ended; a connection where that can't be put back is closed. When another table still points to the one that's gone, a warning names it. That is also what lets a setup make a table again with a foreign key it lacked: make the new one, move the rows with `execute`, drop the old, rename the new. *(Python: the rename leaves the other tables pointing at the right one, and `foreign_key_check` finds nothing.)*
20. A table, a view or an index that isn't there is an error in `drop`; `if exists` in the step is SQL's own way to say it's fine.
21. **The table with the marks is as it was after an `alter` and a `drop`** (136), looked at in the same transaction and undone when it isn't. SQLite doesn't say its name for `alter table plang_setup drop column …`, nor when another table is renamed to `plang_setup` *(Python)*, so the list alone doesn't guard it.

**Left from run 4's reviews:**

22. `create`'s warning is lost when it can't be written: the step answers that error. The same for the warnings above.
23. `set %x% = %row% as dict` and `%table% as list` are refused, though each is one, and whoever writes it means it. Look at what it takes for them to answer the plain dict and the plain list. When it can be done in `row` and `table` themselves, do it. When it needs anything in `dict`, `list` or the type system, leave it and say so in your summary.
24. `SetupRunTests.cs:393` has an `[Arguments]` and a method on one line.

**Fast** (97): a list is what this run is about.

- 10,000 rows in a loop of steps cost 915 ms and 422 MB on a file (the codeanalyzer's bench, `Tools/Bench/record.md`). Most of it is made anew in each step: the action, the values' dict. From a list none of that is there, and SQLite alone takes some 10 ms for the 10,000 in one transaction *(Python)*. Say what one row costs, by its parts.
- The path of a field is worked out once for the list, not for each row. Nothing is copied for each row but its values.
- `insert`, `select` by id and a request app cost what they did in run 4. The new properties cost nothing in a step that doesn't use them.
- A root app's birth grows by some 10 KB for each new action, so by about 70 KB here. That is known and has its reason (139). Don't hunt for it; what is over that is told by its parts.

**Tests.** These C# tests turn green now: `SqlAllowListTests` 19 and 19c (not the build's own check in 19, and not `AnAnswerTheActionCannotHold…`, which are run 6's); in `DatabaseRunTests` `AWholeList_WithNoColumnNamed_Stops`, `ARowWithoutARequiredField_SavesNoRow` and `EachRowOfAListAndOfAnInsertSelect_GetsItsOwnId`; in `SetupRunTests` `AnEventsDrop_WhileADatabaseIsSetUp_IsRefused` and `TwoStepsWithTheSameWords_AreTwoSteps`.

New ones: a `delete` with `on delete cascade` and one with `set null`; an `update` that begins with `with` under `db.delete`; `upsert` on a key, on a unique column, and with two rows in the way; two lists where one isn't read; the third row of five that fails, for each of the three actions, and none of the five there after; a cancel in the middle of a list; a list held in a table, a csv and a json file; a `drop` of a table that a cascading one points to, whose rows are still there; a table made again with a foreign key; the marks table after a `drop column`, a `rename column` and a `rename to`; `snowflake()` in a view, refused; every one of the new actions as a step of `Setup`, started twice.

**New plang tests,** written by you and built by the builder, one behaviour in each: `update/AFormChangesARow`; `delete/InAList`; `setup/ColumnsChange` (a column added, one renamed, one dropped, and a table dropped); `execute/EachRowItsOwnId` (rows copied into another table, in words).

**Teaching:** `os/system/modules/db/` gets a description, notes and examples for each of the seven, and `insert`'s get `Row` and `Field`. What has to be taught, beside what each one is:

- `insert or replace` in a step is `upsert`. `or replace` deletes the row that was there (87).
- An `insert` with a `select` in it is `execute`, with `snowflake()` for the id. An `insert` under `execute` names the id too.
- `add column … not null` needs a default, and it can't be `current_timestamp`: SQLite's own rules.
- An `update` or a `delete` has the `where` the step has. A step with none gets none, and the writer never leaves one out.
- `query` and `execute` are for SQL that is none of the others. A step that says `execute sql "delete …"` keeps `execute`.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name.

## Builder

Thirteen plang tests are built and green after this run:

- `update/RowsChanged`, `delete/RowsTaken`, `insert/ListAndForm`, `upsert/SameIdBothTimes`, `query/OtherSql`, `setup/AlreadyThereGoesOn`;
- the coder's four new ones;
- three of the type `table` that could have been built after run 4 and that my brief left out: `app/type/table/ADotIsAColumn`, `TheTablesOwn` and `ListStepsTakeIt`.

`select/ContainsInWords` gets a step that looks for `Apple`, since today it would pass without `lower(@part)` (tester, v13).

If a step builds wrong, read the whole prompt first. Say how many of the steps built right the first time, and tell apart the ones where the writer chose the wrong action of the ten. A `.pr` is never edited by hand.

## Codeanalyzer

- Your bench gets an `update` step, a list of 10,000 rows in one step, and the same list into a table that has two foreign keys. Compare the rest with your own first row.
- `code/sqlite/this.cs` read whole: ten actions through it, and what they share is written once.
- The lists in `allow/` read whole, with rule 2: no list may let an action write what isn't its own.
- No new "is it a dict, a list, a table?" (105), and nothing new on a locked type.

## Security

- Rule 2: SQL whose first write is allowed and whose next isn't, by any way you find (`returning`, a `with`, a trigger or a view in a file somebody gave).
- The table with the marks, through `alter`, `drop`, `execute`, `query` and `upsert`.
- Foreign keys off during a `drop`: that they are on again after an error, a cancel and a time limit.
- `snowflake()`: who can call it, and from where.
- A form somebody sent: a field's name, a field that is a dict or a list, a secret in one, a million rows.
- `query`: every pragma, and what `explain` tells.

## Tester

Break each numbered point in turn and see a test go red. In particular: a list where one row fails and the others stay; an `update` of a list where one row changes nothing; the count when a foreign key took rows along; a `drop` that takes another table's rows; an `upsert` that answers the new id for a row that was there; the second of two lists unread.

## Questions

Nobody is watching the chain. What needs an answer goes into your `verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. Ask, and don't build, when it needs a new member on the locked core, or when the plan and the code disagree about what a developer sees. Anything smaller you settle, and say so in your summary.
