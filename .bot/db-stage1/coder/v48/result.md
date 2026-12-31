# v48: what was changed

1. **The replace question** (`hook/table/this.cs`). `Look` works out once whether the statement, or a trigger in it, puts rows in others' place, and only when an
   event is before an update of the table. `Guard` answers the error whole, and asks SQLite how far in the row goes only then. `IsReplaced` on the hook is gone.
2. **The statement's tables** (`statement/this.cs`). `Table(name, schema)` answers one, and asks the schema the first time. The dictionary is private.
3. **One question for a table** (`schema/this.cs`, `Table`): `pragma_table_xinfo` once, where it was four. So a build asks less than before v47.

**Measured** with a throwaway test: `delete from items` of 20,000 rows with an `after delete` event, six runs on planghost.

| | bytes |
|---|---|
| v47, by codeanalyzer | 9,214,672 to 9,224,192 |
| the call skipped, by codeanalyzer | 8,092,848 to 8,096,992 |
| v48, five of six runs (the sixth: 8,263,304) | 8,194,512 to 8,198,584 |

The probes aren't the same one, so the last 0.1 MB between the last two rows isn't told. There is no byte pin: the two states are 12% apart in a whole step, and
a pin there moves with what else the sweep runs.

**Behaviour is the same**, and no test was changed: the 174 of `EventTests` are green, the replace cases among them.

**The case that stops too much is wider than v47 said**, as codeanalyzer notes: a file's own trigger that only updates rows of the guarded table, in a statement
whose foreign key deletes rows of it, stops the step too. It takes a file somebody else made. Not run.

**Left as it is:** `id integer primary key desc` counts as the row's number, though SQLite says it isn't. There `set rowid =` runs the event on `id` once too
often.

Smells checked on the diff: eager placement and naked collection (both fixed), second answer, stray helper, creative name. No hit. New names: `Row` on the
schema (private), `Table(name, schema)` on the statement.
