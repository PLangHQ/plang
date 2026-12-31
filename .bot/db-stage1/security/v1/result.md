# db stage 1: security's read of the plan (9bf967f1a)

By reading only. Verdict: **pass**, with seven conditions (C1–C7) that go into the plan or its tests before the coder starts, and one finding to change (F1, decision 51). Nothing found closes a door stages 2 to 4 need. Rated by the threat model: the user owns the app; the danger is a value that came from outside (a request's id, a sent field, an llm's SQL, a downloaded app's Setup).

## Findings, worst first

### F1 (medium, change before build): decision 51 passes a data source down to the goals it calls

`set data source` holds for the goals of the same file that its goal calls. A goal written for `data` and called under `set data source users/%customer.id%` goes to that user's database. The build checks its SQL against both sources, and a table that has the same name in both passes: `permissions`, `settings`, `log`, `users`.

Attack: `CheckAdmin` reads `permissions` in `data`. `AddOrder` says `set data source users/5` and calls it. If the users' setup goal also makes a `permissions` table (a profile, a flag), `CheckAdmin` asks a table in a database the user writes. The answer is theirs, with no error and no build warning. It is dynamic scoping applied to the question "whose data is this".

Fix, any one of: (a) a called goal is on `data` unless it names its own, and `set data source` holds only in the goal that says it (this is Ingi's decision 10 without the architect's second half); (b) a callee inherits only when it can't be reached any other way (every caller in the file sets the same source), else the build stops and says so; (c) a step that names no data source in a goal reached under two sources stops the build instead of being checked against both.

Also: a goal started in parallel before a later `set data source` must keep the source it was started under (resolve at the call, never at the step's run), and the name must be resolved to a value when `set` runs: `set data source users/%customer.id%` stores the folder, not the template. If it is read again at each step, `set %customer% = other` in the middle moves the rest of the goal to another user's database. Tests: a goal called with a source set and with none; a parallel branch across a later `set`; a variable changed after `set`.

### F2 (medium, a condition): the authorizer on a pooled connection (point 6)

My first read holds only if the authorizer is set per statement, not per connection.

- Each action has its own list (`select` ≠ `execute` ≠ `create`). A pooled connection that last ran a `create` in Setup keeps that list into the next `select`. Set the list before every prepare, and on return to the pool set one that refuses everything, so a path that forgets gets a refusal and not a wide-open connection.
- The authorizer is asked when a statement is **prepared**. A prepared statement cached under a wide list and reused under a narrow one keeps working. Never cache a statement across actions: the key is the SQL and the action's list, or no cache.
- The callback is a delegate: hold it for the connection's life (a static or a field). If it is collected, the process dies on the next prepare.
- Set on every connection the provider opens: `sqlite3_limit(SQLITE_LIMIT_ATTACHED, 0)` (stage 3 raises it itself, for the connections it attaches), load extension off, `DBCONFIG_DEFENSIVE` on, `trusted_schema` off, `SQLITE_LIMIT_LENGTH`, `LIMIT_SQL_LENGTH`, `LIMIT_VARIABLE_NUMBER`, `LIMIT_LIKE_PATTERN_LENGTH`.
- The authorizer sees names after resolution (a view or a trigger's table too), in any case and quoted, `main.`-qualified or not; the reserved table (point 5) is refused by that name, never by a look at the text.
- A statement in memory (the build's, the `select` on a missing database) gets the same list.
- Run it from C# first, as decision 53 says, on a pool: the test is one connection used for `create`, then for a `select` with `drop`, then for `attach`, in that order.

### F3 (medium, a condition): the setup goal that runs in the middle of a step (point 1)

Decisions 50 and 24c are sound as designed; five things must be written down.

1. **Whole paths.** "Reads only the variables in its name" is the whole path (`user.id`), not the root: `%user.role%` in the setup goal of `users/%user.id%` stops the build.
2. **Its steps stay on its own database.** Every step of a data source's setup goal goes to that data source. One that names another (`from data source data`) or `set data source` stops the build. Otherwise a setup goal that runs under a user's request writes in the main database.
3. **No recursion.** The first write makes the database, then runs its setup goal. That goal's own `insert` is a write to a database that is being set up: it must not start the setup again. The test is a setup goal that inserts.
4. **How a used name meets the written one.** By the written parts, not by the folder text. `users/5/x` written as a literal must not match `users/%user.id%` with `5/x`. A literal name that fits a variable name's pattern (`users/5` beside `users/%user.id%`) stops the build: otherwise two data sources, with two setup goals, share one file.
5. **Where the value comes from.** In 24c the used name's own value, never the signed-in user's. The test exists (24c); add one where the used name is a literal.

Also: events. A setup goal's db steps fire the app's db events as any step does; an event handler that writes to that database starts the case 3 over. Say that setup steps fire none, or test that they can't loop.

### F4 (medium, a condition): the first write makes a folder for any id it is sent (points 1 and 2)

`users/%customer.id%` with an id from a request makes one folder, one file and one setup run for every value an attacker sends. The plan says that check is the program's. It's a real cost and a disk-fill, so:
- A value is capped in length (64 characters, say; the code form is three times as long, and a path component is 255 on most file systems). Past it, the step stops. The test is a 10,000-character id.
- Windows device names (`con`, `prn`, `aux`, `nul`, `com1`–`com9`, `lpt1`–`lpt9`), compared on the whole value, are written in the code form too, as a name in a folder is still a device there.
- A per-database size cap that plang sets itself (`max_page_count`), since a user's database is written by the user. A program can't set a pragma; the provider can.
- The docs say in the first lines: only write for ids you have checked.

The `select` side is good (decision 45): flags on the read's open are `READWRITE` without `CREATE`, so that a read of a missing file can never make a 0-byte file. The in-memory database is private, not `file::memory:?cache=shared` (a name would share it). The file is looked at again at each read; the open handle count is capped.

### F5 (low): what the record of setup steps trusts (point 5)

- **A program's own SQL.** A reserved table in each database, and the system database, are reached by program SQL only if the authorizer lets a name through. Refuse the reserved name in every action but the provider's own (point F2). `get tables` hides it (row 36). A pragma on it (`table_info`) is refused too. Test: `select`, `insert`, `drop`, `alter … rename to`, a view over it, a trigger on it, quoted and schema-qualified, each refused.
- **A path given to `create data source`.** It goes through the gate. Refuse any path inside `.data/.db/` (so a user's database is only reached by its name and its code form, never by a path that skips the encoding) and any store (`path.IsStore(...)`, as `permission/code/Default.cs` refuses a store). Test: `.data/setting/data.sqlite`, `/.data/.db/users/5/…`, a link to it, `../`.
- **A brought database.** The record lives in the file, unsigned: whoever writes the file can say a step has run. A user's own file that holds the steps' hashes skips what keeps the app's rules (a trigger, a check). The plan's "whoever brings a database of their own renames it" is the developer's act and stays. If the app ever takes a database a user uploaded, it has to run its setup on a copy of its own. Say that in the docs.
- **The system database.** The non-db steps are recorded there after they have run, so "once in the whole life" is "at least once" when the process dies between, and two processes on one folder can both run a step. Say so in decision 56; keep the steps that must be once idempotent. And a deleted `.data/setting` runs every step again, including a destructive one.
- **The list of data sources** is the data source itself by its tags: a row read back picks its provider by its kind's name. A kind that names a class not loaded stops the step; it never loads anything by itself. Test it with a row whose kind is `../x.dll`.

### F6 (low): `Setup` and `create`/`alter`/`drop` (point 4)

Decision 60 is right, and the enforcement must be the authorizer plus the action, not a flag on the frame alone:
- "While a database is being set up" must be held by the run that does it. A goal that the setup goal calls is allowed (the developer wrote the call); a goal reached from a request or an event while it runs is not. Test: an event handler fired by a setup step runs `drop table` and is refused.
- `db.execute` and `db.query` refuse `create`, `alter`, `drop`, `create temp …`, `create virtual table`, triggers and views, everywhere. Only the three actions in setup do them.
- A `Setup` goal reached from outside (`plang Setup` is already refused; a sent goal named `Setup`) never runs.
- At build, `create data source` makes a database in memory and never opens its path (a downloaded app's `Setup` must make no file at build, as decision 25 says). Add a test: a build of an app whose `create data source` has a path makes no file.

### F7 (low, stage 3): the alias of an attached database

"What SQL calls each one is its name up to the variable (`users`)". Two data sources `users/%a%` and `users/%b%` in one transaction have one alias. The second attach fails or, worse, one is read as the other. Refuse two in one transaction with the same alias, and write the alias from a fixed set of characters (a name is put into SQL here, and can't be a parameter). `main` and `temp` stay refused. Not in stage 1.

## Also

- **`in (%ids%)`**: the list is a parameter for each. Cap its length (below `SQLITE_LIMIT_VARIABLE_NUMBER`, 32766), and refuse a longer list in plang's words, not SQLite's. A cap on the rows a `select` answers also helps (memory).
- **Time, memory:** the progress handler covers CPU; add `sqlite3_hard_heap_limit64` and `LIMIT_LENGTH` for `randomblob(1e9)`, `zeroblob`, `printf('%.*c', …)`.
- **Ids:** a snowflake is time plus a counter: guessable. The docs say that an id is never a secret or a capability. `insert … id=%id%` and `upsert` with an id from a request overwrite a row of that id: the program's check, the docs say so.
- **Errors:** by code (decision 26) is right. Debug carries SQLite's words; they name columns, not values. Keep the SQL's parameters out of debug, since a parameter may be a secret.
- **The build's llm** sees tables and columns, never rows. Its answer is checked by the authorizer in memory, so a hostile step text (from a downloaded app) can at most write SQL the list allows. The saved SQL, not the llm, runs at run time.
- **Stage 1 closes nothing stages 2 to 4 need.** Stage 2's SQL from a variable stands on the same authorizer lists plus the `allow` tables list; F2 matters more there, since the SQL is not the developer's.

## Conditions for the coder

C1 F2 as written, with the pooled-connection test first (decision 53). C2 F1: change decision 51 and add its three tests. C3 F3's five points as decisions or tests. C4 F4's cap on a value's length and the device names; the size cap `max_page_count`. C5 F5's refusals as tests (reserved table, path into `.data/.db/` and the stores, kind that names a file). C6 F6's tests (event handler in setup; no file at build). C7 the docs: the first line of the guide says only ids you have checked; "once" in decision 56 is at least once for non-db steps.
