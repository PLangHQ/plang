# Stage 1, Part B: the shape

Patterns: a type per kind, decided at birth; one door; the first asker loads it; the value answers.

## The classes

| Class | What it is |
|---|---|
| `type/schema/this.cs` | A schema: `Name`, `Path` (null for the short form), `Property` (its fields, a `property.list`), `Rule`. Made once, never changed. |
| `type/schema/list/this.cs` | The app's schemas, on the type list, over its maker's. `Load(path, context)`: the one read from that file, read again when its stat differs. |
| `type/schema/serializer/Reader.cs` | The json schema file: its words, each refused by name and place when plang doesn't take it. |
| `type/schema/field/this.cs` | The one place a field's type is read, with the closed list of 31. Both forms ask it. |
| `type/rule/this.cs` | What a rule is: its word, and `Check(value, problems)`. |
| `type/item/dict/rule/` | `required`, `additionalProperties`. The rest of the rules are stage 2. |
| `type/item/dict/kind/element/this.cs` | `dict of number`, as the list has. |
| `type/item/null/missing/this.cs` | A field the type has and the data doesn't: a null holding the field's type. |
| `error/validation/this.cs`, `list/` | A problem (`field`, `rule`, `message`), and the list: 100 at most, and whether there were more. |

## Who asks what, and when

1. **The step's type.** The type's reader builds what it can at once: a name, a kind, a short form. A type that names a file answers as it was written, a text or a dict, its letters kept. `variable.set` asks its `Type`, that is no type yet, and `type.Select` makes it: it loads the files named, then builds. This is the goal's way (`Data.Value<T>`, `IsSelected`), so nothing is read before the step runs.
2. **The type.** `{dict, schema}` is one object, made once and kept by its schema. A list of orders is the list's element kind holding that type. `Face` answers the schema's name, so `!type` is `createUser` and `list<order>`. `Property` answers its fields.
3. **Making.** `as` goes through the birth, `type.Create`. It first reads what is still unread inside the value, since that takes a wait and `Make` has none: a read that fails is the read's own error (28). Then `Make` makes each field by the field's type, through `Make(raw, data)`, and the rules look at the result. A list makes each row at once. A dict or list that has a schema is never "already that type" unless it holds the same schema object.
4. **Problems.** Each maker adds its own to the `ValidationError`, and the one above puts its field or `[2]` in front. A type's own reason is never passed on: the field says what it must be.
5. **A missing field.** `dict.Get`: the entry, then the type's field as a `missing`, then the dict's own members, else not found. `missing` answers its type's fields the same way, so an address not sent works at any depth.
6. **Is it there?** `variable.Has(context)`, internal: read, and not a `missing`. `exists` and `set default` ask it. The value carries the answer, so it is still "not there" after a `call` (34a).
7. **`is createUser`.** `Operator.IsType` asks the schemas for a word that no type or kind answers. They look among those read, then the goal's folder, then the app. The value answers by its type's name, or by its path when the step gave one.

## What the locked core gets

All in decision 16: `type.Schema` (`[Store]`), `type.IsSelected`, `type.Select`, `schema` in a type's written form, the schemas on the type list, the dict's element kind, `variable.Has`, `null` answering its fields, `%!error.validation.list%`.

Inside, with nothing new to call: `Equals`, `GetHashCode`, `Is`, `Same`, `Face`, `Property`, `Kinded`, `Identify` and `Full` keep the schema; `null` is no longer sealed. In `variable.set` the two comparisons by hand go, and the type answers.

With no schema, a dict's `Get` costs one check for null, and only when the entry isn't there.

## Three questions

1. **A field that is a list, sent one text.** Plang makes a list of one of it (`"a"` as list). Json schema says it doesn't fit. I would refuse it: rule `type`.
2. **`type.Property`** in a type's written form is also on 16's list. I see no use for it in stage 1: the short form is written as `schema`. I would leave it out.
3. **A type from a variable** (`as %t%`, where `%t%` is a dict): I would send it through the same reading as a step's, so it takes `schema` and refuses a word types don't have. If `%t%` came from outside, its sender would then pick which schema file is read. I would refuse a file there: a file is named by the step.
