# coder v20: run 7, data sources in a running program

The brief is `architect/plan/brief-run-7.md`; its numbers are in brackets. C# alone. Baseline: run 6's gate (`../v19/gate-tests.md`,
b4a392e26, planghost); production code hasn't changed since.

## Who knows what

- **`module/db/source/this.cs`** is a data source: a value written by its own tags (name as written, path, kind, setup goal), and with
  the values of its name it is one database's (`users/5`) [1, 3, 14]. It knows no SQLite.
- **`module/db/source/name/`** is a name: its parts, written or a variable, how a step's finds Setup's, which two can't stand together [5, 6].
- **`module/db/source/list/`** is the app's data sources, `data` first. It lies at `app.goal.list.Setup.source`: Setup is where every
  `create data source` is, and it is there once for each app. The first asker loads it from the app's store; an app in its maker's
  folder has its maker's list, as it has its stores [4].
- **`module/db/source/set/`** is what `set data source` leaves in the frame's `property`: the data source with its values, and the
  place it was said (the steps and actions between the frame and it) [11 to 14].
- **`code/Sqlite.cs`** finds the file for a data source (`code/sqlite/folder/`), its database, and closes what nobody uses [8, 17 to 21].
- **`goal/setup/run`** runs Setup and a data source's setup goal; who keeps the marks is handed to it (`goal/setup/IMark.cs`) [30].

## The walk [10 to 15]

Outward from the step's frame: a run of a setup says its own data source; a frame's sets, the last one said before the place the step
comes through; an event's frame hands on to what the step it ran for says. It ends at the root, and where the chain leads to another
actor's. It asks a frame for its `property` through `GetItem`, which makes nothing: `call.property` keeps its list among what lies on
the frame, a private change, no new member.

## The setup goal [22 to 30]

The provider asks the data source whether its marks are all there, and if not runs `source.Setup(marks)` in one transaction. The
goal runs under a data source of its own instance, which the provider ties to the connection that has the transaction, so a step
under it finds that connection by the data source the walk answers. The connection is lent one step at a time; a write in it is a
savepoint. A read where there is no file does the same on a database in memory, thrown away with its rows.

## Order

1. Tests for names, folders, the stack, the setup goal, the limit, the errors: seen red.
2. `source`, `name`, `list`, `set`, the actions, `Source` on the ten.
3. Provider: key, folder, given path, in-memory only after its first write.
4. Setup's run, the lent connection, the read where nothing is, the wait for the place to write.
5. The limit, the 256 MB, the error that names who has the table.
6. Mutations, measurements, golden, `./dev.sh full` on the last commit.

## Settled by me (small)

- A step's variable opposite a part Setup wrote out finds nothing: a value never picks which data source.
- A second `create data source` with the same written parts takes the first one's place at run; the build refuses it (run 8, row 18b).
- `data` counts among the names two may not share, so `%x%` alone is refused.
