# v42: what was built, and what to know

## Patterns

- **One door:** `Get` of `module/this.cs` asks the module's node, then its actions. Nothing else in the core is changed.
- **The value answers:** the data sources are the item the door finds (`db/source/list/this.cs`), and each has its own tables (`db/source/this.cs`, `table`).
- **One question, one answer:** which data sources hold for a step (the app's, or what the build knows) is asked at one place, `Held`.

## What a path is now

| Path | Is |
|---|---|
| `%!db.source%` | the data sources |
| `%!db.source["shop"]%`, `%!db.source.shop%` | one of them; one that isn't there is an error naming those there are |
| `%!db.source["users/%user.id%"]%` | the one each user has, as Setup writes it, also when `%user%` is set. `users/5` is refused, and the error says the name to use |
| `%!db.source["shop"].table["users"]%` | the table in that one. The error for a table that isn't there names those of `shop` |
| `%!db["source"]%` | the action `create data source`, as `%!db.source%` was |
| `%!db.source.on.start%` | refused at build and at run, and the error says `%!db["source"].on.start%` |

## Choices

- **A node is a public class.** `build/goal/list` has an address like a node's but is internal, so it isn't one. `db/row/list` is no item. A test has both.
- **A name every module has a member of** (`file.list`) is that member, as before. The walk over every action leaves those out.
- **The refusal of a moment** is needed: every item has the core's `start` and `end`, so `%!db.source.on.start%` would have been bound and never run.
- **The build's list** of data sources is a type of its own in the type list, since the class it is made from became one. No step can name either.

## Seen, not changed

- `%!db.table["users"].on.start%` is bound and never runs, for the same reason: every item has `start` and `end`. It was so in v41. The fix is small:
  `db/table/this.cs` gets a `Refused` of its own, and the one in `db/table/column/this.cs` refuses more than it does now.

## Smells checked

Fork, second answer, middleman, verb+noun, late stamp, static, naked collection: none in the diff. New names: `Held`, and `Find` made virtual, both inside the module.
