# v19: events on tables

## Before the teaching
No phrasing gave a table event. All bound the db action (`%!app.module.db.insert.on.start%`), and Icelandic "after
insert into orders" inserted a row and then called the goal. The prompt listed every kind of thing with an event, and
tables were not among them.

## The teaching
- `on/module.description.md`, `on/event.description.md`: rows of a table or a column are events.
- `on/event.notes.md`: the table, column and data source paths; their moments; what `%!data%` and `%!data!old%` hold;
  never the db action. The action `db.source` takes brackets (208).
- `on/event.examples.md`: five steps, with table names the measured ones don't use.

## Measured, five builds each
| | English | Icelandic |
|---|---|---|
| after phone in users is updated | 5/5 | 5/5 |
| after insert into orders | 5/5 | 5/5 |
| before delete from users | 5/5 | 5/5 |
| after select from salaries | 5/5 | 5/5 |
| after insert into orders in data source shop | 5/5 | 5/5 |

- Ten ordinary inserts, updates, deletes and selects (one in `shop`), five a language: 50/50 as before, none an event.
- `after action db.source`: `%!app.module.db["source"].on.start%`, 5/5.
- Three builds of events that are no table's (a variable, each step, a channel, an action, an Icelandic variable):
  as before.
- Most event steps carry `Unsure`: the decider rates `on.event` around 0.90. No retry came of it.

## The 14 tests
All built in their words, none changed. Every event is on the table or column named, in the data source said.
`plan/db/start.goal` is built with the renamed test. `plang --test --test.list=plan/db`: 60 pass, 0 stale.

## Seen once, not fixed
In one build `create table orders` was written as a table `order` (refused as SQL, then quoted on the retry, so the
build saved it). All of `test/plan` was in one app, and the prompt said `This app's schemas: … order …`, another
test's. Six rebuilds of that goal alone were right. A table renamed from the step's words passes the build when its SQL
runs: nothing in code holds a `create table`'s name to the step.

## Fixtures and goldens
`TheStageOneRequest_IsThePinnedOne` moved by the `on` module's line and the five example steps; re-pinned,
`PickListTests` 9/9. `ConfirmTemplateTests`, `LineTwinTests`, `PickOptionTests`, `TypePageTests` green;
`ModulePageTests` has the known red. I did not run the full suite.

## How it was built
In a scratch app over a copy of `test/plan`, with a freshly saved key, and the `.pr` files copied back unchanged (run
12's `SettingsUnreadable` in `test/.data`). The first run with the keys ended `MissingLlmKey` as expected, the second
saved `CheckKeys`. The scratch app is deleted.
