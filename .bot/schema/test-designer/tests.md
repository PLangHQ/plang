# schema: stage 1's tests, as seen

C#: `PLang.Tests/Modules/App/Modules/schema/` (`SchemaMakeTests` rows 1-20, `SchemaFieldTests` 21-34, `SchemaNameTests` 35-45, `SchemaFileTests` 46-57, `SchemaStaysTests` 58-60). The method name starts with the row (`S27_…`; `Mine_…` for added ones).
plang: `test/plan/schema/`, 6 goals and `start.goal`. No `.pr` yet: `plang --test` says 6 could not load.

Run 2026-12-24 on 0ca91d368, no production change: **90 C# tests, 81 red, 9 green** (`./dev.sh test Schema` also takes 6 older tests with "Schema" in the name).

Green: row 38, row 58 (5), row 59 (2), row 60. Every red schema row fails with `Unknown type '…'` at the set, except row 44 (see finding 2).

## Findings

1. **The short form can't be told from a type's own written form.** `Type={name: "text", phone: "text"}` succeeds today and `phone` is dropped: it is read as the type `{name: text}`. The plan's own example `as {name: text, phone: text}` has a field called `name`, and `kind`, `strict`, `template` collide the same way. The tests write it as a quoted string, `Type="{name: text, age: number}"`. What the builder writes needs a decision.
2. **Row 44 could pass without the work.** Today's `Unknown type '{name: txet}'` holds both words. The test also requires that the message doesn't quote the whole list.
3. **The type's name is lowercased:** `Unknown type 'createuser.schema.json'` for `createUser.schema.json`. On Linux the file path must keep its case, and `%form!type%` is `createUser` (row 35).
4. **A type the builder can't mean is accepted today:** `Type={name: "list", kind: "u.schema.json"}` on a dict succeeds, and it stays a dict.
5. `Type="createUser.schema.json"`, `"list<order.schema.json>"` and `"dict<number>"` all get past the formal reader and are refused as types. `"json"`, `"text/md"` and `"image/gif"` as quoted strings are `UnknownType` today; they are written `{name:…, kind:…}` (row 58).
6. "Today" on a plain dict (probed): write out and `"Call %d.phone%"` stop with `VariableNotFound`, `isempty` is true (row 26); `exists` is false and `set default` writes (rows 31, 32); `where phone is empty` with no row holding it is `FieldNotFound` (row 33). Rows 31 and 34 say green, but with a schema they are red like the rest.

## Where I read a row one way (say if it's the other)

| Row | Read as |
|---|---|
| 15 | the field is `[1].id` |
| 18 | "no field" is an empty `field` |
| 20 | the message holds "more" |
| 3 | the message holds "whole number" |
| 24 | the error names the file and `default` |
| 54, 57 | "read once": the file is rewritten with the same size and time, and the old fields are still used |
| 56 | two starts at once are both right; "one read" isn't observed |
| 59 | read 872, write 3896, 3887 per row (two fields), the same over three runs; each may grow by less than 24 |

## Added (mine)

| Behaviour | Test |
|---|---|
| a value of one schema set as another is checked by it | `Mine_ASchemaValueSetAsAnotherSchema_…` |
| the schema stays with a value set to another variable (plain, `as dict`, the same file), put in a dict, or in a list | `Mine_AValueMoved_…` (5) |
| a goal handed the value knows its fields | `Mine_AGoalHandedTheValue_…` |

Not started: the stage 4 list.
