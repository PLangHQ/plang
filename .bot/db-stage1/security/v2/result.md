# security v2: result (plan at bce0a0db3, read only)

**Verdict: pass.** Nothing critical or high. Three mediums to write into the plan before events are built (E1, E2, E5b), the rest low or a sentence in the docs. Nothing Ingi has decided is unsafe. Two of his decisions need a guard written beside them (whole rows to the event goal, an event with no data source), see 3.

On 62 (the warning kept): accepted. Ingi's branch for a builder that knows its callers replaces it. Until then the run stops on a table the data source doesn't have, which is the part that holds.

## 1. Can a program's SQL reach plang's temp table, or get its own trigger past by the name? (medium E1)

Yes, in three ways if the plan stays as written ("let plang's own through, and only that one" doesn't say how).

a. **Reach.** The temp table sits on the same connection the program's SQL runs on. `insert into changed …`, `delete from changed`, `select * from changed` all resolve to the `temp` schema first, because SQLite searches temp before main. A program can forge or erase noted rows, or read other steps' rows waiting for their event goal (after a transaction, 81). Today the program's SQL is the developer's own and has no variable, so this is not an attack. In stage 2 SQL comes from a file or a variable, and then it is.
   - Fix: the program's authorizer list refuses every action whose database argument is `temp`, and `sqlite_temp_master`/`sqlite_temp_schema`. The authorizer is given the real database, so an unqualified name that lands in temp is caught too.
   - A user table that happens to be called `changed` is also shadowed by plang's. So plang's names carry a prefix the build refuses in a user's `create table` (as it refuses the record table), and a random part per connection.

b. **Trigger by name.** The authorizer is asked about the statements inside a trigger, with the trigger's name as its fifth argument. If plang lets a trigger through by name alone, a **persistent trigger in a file the user brought** (stage 1 allows a user-brought file) named like plang's would pass, and its body could write into plang's temp table. The authorizer is not told which schema the trigger is in.
   - Fix: plang's trigger and table names hold a random 128-bit part made per connection and kept in memory, so a file made before it cannot name them; and the program's list lets through only a body that inserts into that exact temp table, and only while plang's own statement is the one being prepared (the list is per statement already, C-F2).
   - A file the user brought that holds triggers or views the app didn't make: refuse at open, or say in the docs it runs them. I'd refuse: they run with the app's rights on every write (`trusted_schema` off limits their functions, not their writes).

c. **Create.** `create temp trigger` and `create temp table` by a program: refused (E15), also written in a comment or in a second statement of one string (one statement per step is held by the C# prepare).

## 2. Connection from a pool: is dropping both on return enough? (medium E2)

Not alone. Four things to write:
- **Order.** Roll back first, then drop. Temp objects are transactional: a drop inside a transaction that is then rolled back comes back. And check on **checkout**, not only on return, that `sqlite_temp_master` has nothing of a past user (a crash between them leaves it), and close the connection and don't pool it when it isn't empty.
- **Install at checkout, not at bind.** With a pool, an event bound while connection A is out is not on connection B, so a request that runs on B changes the row and the event never runs. The plan says "made only when an event listens"; that must mean every connection when it is checked out, for the events the app has then. A missed `before` event is a guard that isn't there, a missed `after select` is an audit with a hole.
- **Read the rows out before the connection goes back.** The goal runs after the step or the transaction; its rows have to be values by then, not a read of a temp table on a connection another request may hold.
- **Other connections to the file aren't watched.** A second process, another app on the same folder, or `sqlite3` on the file fires no event. Say so in the docs: an event is the app's own, not a database's constraint. A guard that has to hold against others is a constraint or a trigger in the file's own schema.

## 3. Can the event's goal show somebody a row they couldn't have read? (low, a guard to write)

By the plan: not by itself. The rows are only those of the step's own data source, and the goal runs for the actor that bound it, so it reads nothing the actor's app couldn't. Three conditions:
- **Only the step's own data source.** Decision 78 says an event with no source "is for every data source that has the table". Write: it fires for the source its step ran on, with that source's rows, never for the others, or `users/5` could be handed `users/6`'s row in a request.
- **Whole rows carry columns the step never named.** A step that updates `phone` gives its goal `password_hash` too. This is Ingi's decision ("whole rows") and it's the app's own code, so fine, but a goal that writes `%user%` to output shows the column. A sensitive column keeps its mark and is `****` in `View.Out` (it does today: the mark travels with the value), so test E3 with a sensitive column.
- **Whose rights.** The goal runs on the actor that bound the event, and a sub app can bind nothing on its maker's data (69). Keep that test: a sub app's `after select from salaries` is never fired by its maker's step.

## 4. A select's reading can stay open: can a request hold connections till none are left? (medium E4)

Yes, two ways.
- **Deadlock inside one request.** A goal opens N selects and reads none to the end (a loop that keeps only the first row). With a pool of N the next step waits for a connection that the same request holds. No error ever.
- **Slow requests.** An open reading holds a read transaction. A request that waits on a slow client or an `ask` between rows holds its connection and blocks the WAL checkpoint; N such requests take the pool.
- Fix: one connection per request per data source, shared by its open readings (SQLite takes many statements on one connection), so a request never needs a second; the number of open readings per request has a cap, and past it the oldest is read to the end (a table in memory, as the plan already does at a goal's end); a reading is also read to the end before the request waits on its channel. Waiting for a connection has a timeout that gives an error in plang's words.
- Note on the fallback: "read the rest at once" turns a held connection into memory. A `select` of a huge table whose rest is read at a goal's end can fill memory. Not asking for a fixed row limit was decided, a **setting** with a large default isn't a number nobody chose; say that in "Later", and test it, E4b.

## 5. A `before` event can stop a delete: which ways round it? (medium E5b, lows)

- **`insert or replace` and `replace into`** delete the row they replace and, unless `recursive_triggers` is on, fire no delete trigger. So neither a before nor an after-delete event sees it. Fix: plang sets `recursive_triggers = on` for its connection (its own pragma, the program's refused), and a program's `or replace` on a table with a delete event is refused or counted as a delete by the build. (docs)
- **Rows deleted along with another** (`on delete cascade`, `set null`): plan 78 lets the `after` event run. A `before` event can't stop them, since a plang goal can't run inside a trigger. Fix: take the before events from what the **authorizer names at prepare**, which includes cascade and view targets (the plan already relies on that for the `.pr`, 70), and run those tables' before events first. Without it, say plainly in the docs that a before event guards the step's table only.
- **`execute` and SQL from a file or a variable** (stage 2): same, the before event must be asked from the authorizer's list, not from the step's words, since the `.pr` does not hold the table of SQL that came later.
- **Through a view** with an `instead of` trigger: refused by 1b (no views or triggers in a file the app didn't make).
- **Another connection, process or app** on the file: not seen (2). **`drop table`, `delete` with no `where`, `truncate`**: drop and create are refused for a program already (F6); a `delete` with no `where` is a delete, and with plang's trigger on the table SQLite doesn't take its truncate shortcut.
- A `before` event that stops a step inside a transaction throws, and the rollback holds (E9). Fine.

## 6. PostgreSQL: is "a step is refused until a database can say what a statement does" the right default? Yes, with two things written down.

- It fails closed, which is right, and the refusal needs no setting to lift it for a provider.
- What the SQLite authorizer gives, a provider that has none replaces by what the database enforces, not by a parse of the SQL string (a string check is a filter, and a filter is bypassed). For PostgreSQL: a role that has **only** the grants the app needs (no superuser, no `pg_read_server_files`, `pg_write_server_files`, `pg_execute_server_program`, no `create` on the schema, the `search_path` pinned, no `dblink`, `COPY … PROGRAM` or `lo_import` through it), a read-only transaction for a `select`, and a statement timeout. The password goes through 65 (`****`).
- Until then PostgreSQL gets only the actions plang builds from parts (select, insert, update, delete with parameters). `execute`, SQL from a file or a variable, and an event on a table are refused for it, as the plan already says for what it can't answer ("which rows changed" is not guessed).

## Conditions for the coder (events part, stage "events")

E-C1 temp names carry a random per-connection part and a refused prefix; the program's list refuses `temp` and `sqlite_temp_*` (1a, 1b); plang's table written only by its own statement.
E-C2 a file with triggers or views the app didn't make is refused at open (1b); test it with a persistent trigger named like plang's.
E-C3 install at checkout; rollback before drop; check at checkout; read the rows out before the return (2).
E-C4 an event fires for its step's source only (3); a sensitive column is `****` in the goal's output (3).
E-C5 one connection per request per source; a cap on open readings; wait for a connection has a timeout (4).
E-C6 `recursive_triggers` on for plang's connection; `or replace` on a table with a delete event is refused (5); before events come from the authorizer's list (5).
E-C7 docs say: an event is the app's own, other processes fire none; a before event guards what the step names and what the authorizer names.

Tests to add: a program's `insert into changed` and `select * from changed`; a user's `create table` with plang's prefix; a persistent trigger in a brought file; two pooled connections with an event bound after the first was made; `replace into` on a table with a delete event; a cascade with a before event; N open selects with a pool of N (error and no hang); a sensitive column in an event's rows.
