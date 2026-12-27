# schema, stage 1: the coder's plan (v1)

The plan is the architect's: `.bot/schema/architect/plan/start.md`, decisions 1 to 29 in `summary.md`, rows in `plan/test.md`.

## Part A: what needs no schema (one commit)

| Row | Change | Where |
|---|---|---|
| 45e, 45f | `as` a type a dict, a list or a record isn't, and that isn't made from one, stops: "cannot make a 'number' from a dict value" | the `as` only, `module/variable/set.cs` |
| 45g, 45h, 45j | a dict or a list `as text` is what the text writer writes for it; a kind of text stops by 45e | the `as`, through `text.Writer` and its `Answer` |
| 45b | a word a written type doesn't have is refused by name | the type's reader, and the type's birth from a dict |
| 45i, 45k | green, stay so | - |

Also: the read of each property carried over in `set` goes (the bag never holds a Data).

The line `if (!Takes(native.Type)) return native;` stays as it is: the same door makes a parameter, and holding is what a
parameter counts on. A list slot given a dict is a list of one, made by the slot's own ask (`list.Create`); a slot of a record
type holds its dict until the ask makes the record.

## Part B: the schema

The shape goes to the architect first, a page at most. No code before the answer.
