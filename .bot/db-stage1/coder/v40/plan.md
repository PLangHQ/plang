# v40: events on tables — BLOCKED on one question

Brief: `.bot/db-stage1/architect/plan/brief-events.md`. Read at a98108def (runtime2 is wholly in it). No production code is written.

## The question: `%!db.source["shop"]%` can't be reached by the door of 202

`source` is already an action of db (`module/db/source.cs`, "create data source"). 202's door is for a name that is **none of the
module's actions**, so for `source` it's never asked. Run at a98108def, with a throwaway test on a program that has the data source shop:

| Path | What it reaches today |
|---|---|
| `%!db.table%`, `%!db.table["users"]%` | nothing: 202's door gives it |
| `%!db.source%` | the action `db.source` |
| `%!db.source.on.start%` | that action's moment, which a program can bind to today |
| `%!db.source["shop"]%` | nothing: it asks the action for `shop` |

It's the only such name: of all modules, only `db` has an action with a `<name>/list` folder beside it.
So an event on a table in one data source has no path. It stops 3 of the 28 C# tests (the ones on the data source `old`) and
2 of the 14 plang tests (`AnEventIsForEveryDataSourceOrForOne`, `ASetupGoalsInsertStartsNoEvent`).

| | Way | What it costs |
|---|---|---|
| **A, proposed** | Brackets on a catalog action ask the module's node of the same name (`app.module.db.source.list`), found as in 202. One override of `Get(parent, key, isIndex)` in `goal/step/action/this.Item.cs`; an action with no such node answers as today | A second small door in the catalog. The path stays as in the plan, and `%!db.source.on.start%` stays the action's |
| B | The node is asked before the action, in `Get` of `module/this.cs` | One door, but `%!db.source.on.start%` is lost: an event on "create data source" has no path |
| C | Another word in the path, that is no action's | No more core, but another path than 83 and 202 show, and the word has to be found |

With A the node is asked first: today `["name"]` on an action answers the action's own name, so a data source called `name` would
otherwise not be found. The surface golden has no line for `app.goal`, so A itself shouldn't move it.

## What is built when it's answered

1. **The door** (202) in `Get` of `module/this.cs`: after the module's members, its actions and what every item has, the class
   `<the module's namespace>.<name>.list`, made through its type's own `Create`, handed the module. Then A, B or C.
2. **Nodes**, all db's own: `db/table`, `db/table/list`, `db/table/column`, `db/table/column/list`. The types `db.table` and `db.column`
   declare their moments with `[Events(…)]`, and are `Internal` (203). `source/list` becomes an item, and a data source gets `table`.
   A table is its data source as Setup writes it and its name; with none said it `Has` that table in every one.
3. **A table or column that isn't there** is an error naming those there are, from what the setup goals make (`source.Schema`).
   `on.event`'s `Build` walks the path in the frame of the step it builds, so the nodes know whose Setup to ask, and an error on the
   way refuses the step, where today it's only a warning.
4. **A computed column:** not stored, any event is refused; stored, a `before` is. The side is known in `on.event` alone, so the
   module `on` gets a small interface of its own that a column answers. No virtual on `item`.
5. **SQLite:** the acts of a statement are kept from its preparing; the hook is set around one statement, only when an event listens
   to what it writes; one that deletes and was prepared with no hook is prepared again. A column is read in one place, from a
   statement or from the hook. Kept rows count against `Room`.
6. **`before`:** prepare, give the connection back, run the events with the step's options, then take a connection again.
   **`after`:** once for the step, when the save is done and the connection is back, also when the step then fails (206).
7. **`!old`** on `table` and `row`, internal. **The provider** answers whether it gives old values; E16b is written on that shape.
8. The tests: `ADeletedRowIsOnlyInOld` renamed and extended, E16b, `PreupdateTests` cut down to what no step shows.

## Two things I'd do that the brief doesn't say, unless told otherwise

- **Who listens is asked at each run:** the actor's bound events are looked through for one on a table. The brief says found once for
  each kept statement and actor. But an actor's list is dropped when its last event is taken off, so a statement that held it would
  miss one bound later, and a kept statement would keep the actors of requests alive. With nothing bound on a table the look makes
  nothing. Its cost is measured and reported.
- **An `after select` on a step that copies rows** (`insert into archive select … from salaries`, 204) is handed the step's own
  answer: SQLite doesn't hand over the rows such a statement read.
