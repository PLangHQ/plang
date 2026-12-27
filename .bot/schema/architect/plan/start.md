# schema

A schema says which fields data has and what each may hold. It is a plang type, read from a json schema file. The branch is cut from runtime2 d200c5ae4, and takes in a9fe0e380 (`sensitive`) before stage 1's code.

**Status, 2026-12-27:** all eight stages are built and have passed the codeanalyzer and security; the bench, the tester and the auditor are at the branch's end (238 to 243). Every decision is in `../summary.md`, the tests of all eight stages are in `test.md`, and what the docs must say is in `docs.md`. The additions to the locked core are at the bottom, all with Ingi's yes (the last five: 245). Nothing is added to `View` (26).

## Why

```
- set %form% = %request% as createUser.schema.json
- insert into users, name=%form.name%, phone=%form.phone%
```

Plang can't tell a typo from a field the sender left out. `%form.phnoe%` and a missing `%form.phone%` look the same, so today both are nothing, and the program goes on. `never-set` made an unset variable an error and left fields alone, because of this.

After: a field the schema has and the data doesn't is empty. A field neither has is an error, in every step.

## What the developer sees

`createUser.schema.json`:

```json
{
  "type": "object",
  "properties": {
    "name":  { "type": "string", "minLength": 1 },
    "email": { "type": "string", "format": "email" },
    "phone": { "type": "string" },
    "age":   { "type": "integer", "minimum": 18 }
  },
  "required": ["name", "email"]
}
```

| Step | After |
|---|---|
| `set %form% = %request% as createUser.schema.json` | each field is made its type (`"42"` becomes 42), then the rules are checked |
| the same, with `age` 12 and no `email` | one error: `it isn't a createUser: age must be at least 18; email is required`. The step's `on error` reads them in `%!error.validation.list%` |
| `write out %form.phone%`, not sent | empty |
| `write out %form.phnoe%` | an error: a createUser has no `phnoe` |
| `if variable %form.phone% exists`, not sent | false |
| `set default %form.phone% = "none"`, not sent | written |
| the data has a field the schema doesn't name | left out; kept as it was sent with `"additionalProperties": true`; an error with `false` |
| `set %form.age% = 12` | the same error as above, `%form%` unchanged |
| `if %form% is createUser` | true |
| `if %x% is event.schema.json`, a value of that file; `if %x% is event` | true; false, since `event` alone is plang's own type |
| `if %anna% is person`, an employee, whose schema builds on person | true |
| `validate %data% as createUser.schema.json` | the same as `set %data% = %data% as …`: `%data%` becomes a createUser, or the step stops with the problems and it stays as it was |
| `as list of order.schema.json` | each row is an order |
| `as {name: text, phone: text}` | the short form: fields and types, no file |
| `as dict of number` | any name; a missing one is empty |
| `write out %form%`, a file, http | the plain data, nothing about createUser |

## The shape

**A schema is one more fact of a type,** beside its kind, `strict` and `template`: `{name: dict, schema: createUser}`. Not a kind: a number's kind is its precision and a text's is its format, and both must be able to stand beside a schema. Not a new class of type: a createUser is a dict, and everything that asks "is this a dict" goes on being right.

**The fields are told once,** by the schema. `type.Property` answers them, as it does a record's.

**The type is chosen the way a goal is.** A step holds a goal by its name, and the goal is loaded when the step asks for it (`IsSelected` and `Select`, `type/item/ICreate.cs:88-93`; `goal/this.Item.cs:88`). A type written as a file is held as written, and loaded when `variable.set` reads its `Type`. Nothing is read at start or at bind.

**How a step holds it** (18), in formal and in the `.pr`. The developer writes the left side, the builder the right:

| The step | `Type=` |
|---|---|
| `as createUser.schema.json` | `"createUser.schema.json"`, its letters as written |
| `as list of order.schema.json` | `{name: "list", kind: "order.schema.json"}` |
| `as dict of number` | `{name: "dict", kind: "number"}` |
| `as {name: text, phone: text}` | `{name: "dict", schema: {name: "text", phone: "text"}}` |
| `as {tags: list of text, at: {street: text}}` | `{name: "dict", schema: {tags: {name: "list", kind: "text"}, at: {name: "dict", schema: {street: "text"}}}}` |

A field's type is written as any type is, so a field may be called `name` or `kind`. The type's own reader reads it, and refuses a word types don't have (19).

**The value makes itself, then the rules look at it.** A type makes its values through one door (`type.Make(raw, data)`, `type/this.cs:502`). A dict with a schema makes each defined field by the field's type through that same door, so nesting needs nothing of its own. Then each rule checks the value made.

**A rule is a small class under the type it is about:** `minLength` under text, `minimum` under number, `items` under list, `required` under dict. There is no validator that knows all types. The file's reader picks the class by the word. A word it doesn't know, or one that isn't that type's (`minLength` on an integer), is an error that names the word and where it stands.

### What is asked, and who answers

| Question | Who | Through |
|---|---|---|
| which schema is this file? | the app's schemas, which hold what was read | NEW, one list beside the goal's |
| does the file still say the same? | the same list | stat, as `goal/list/this.cs` does |
| what fields are there? | the type | `Property`, exists |
| does this value fit? | each rule, handed the value | NEW, `type/rule` |
| what does a missing field answer? | the dict, in its `Get` (`dict/this.cs:299`) | an override that exists |
| is this field there? | the variable, which asks who holds it | NEW, internal: `exists` and `set default` both ask it |
| is this a createUser? | the value's type | `Is`, exists |
| how is the type kept? | the view, which shows a type's `Schema` by its `[Store]` tag, as it does any member | `Shows`, exists |

### A missing field

The dict answers in this order: its entry, a defined field (empty, holding the field's type), its own members (`count`), else not found. So a field called `count` is the field. Inside an address that wasn't sent, `%form.address.street%` is empty and `%form.address.stret%` is an error: an empty value asks its type's fields too.

A null sent for a field that isn't required is as left out: the dict doesn't hold it. When the schema allows one (`"type": ["string", "null"]`), it is held, and the field exists.

### `is createUser`

A value of any `createUser.schema.json` answers yes. For any other value the word must still be known, or a typo would quietly be false. It is known when the app has a file of that name: one already read, one in the goal's folder, else one anywhere in the app (looked for only then). So the answer never hangs on what ran before. A file found that way is remembered. A word from a variable (`is %kind%`) is never looked for on the disk (48). A path (`is orders/line.schema.json`) names the one file. No such file is today's `UnknownType` error.

**A file with the name of one of plang's own types** (73): `is event` asks for plang's event, `is event.schema.json` for the file's, and `%x!type%` says `event.schema.json`. So a value is never taken for one of plang's own.

**One that builds on another** is that one too (46, stage 2). `employee.schema.json` says `"allOf": [{"$ref": "person.schema.json"}]` and its own fields. An employee has both schemas' fields and keeps both schemas' rules, `if %anna% is person` is true, and `%anna!type%` is `employee`. `set %p% = %anna% as person.schema.json` makes a person, with a person's fields only.

### The rules

**Taken**

| About | Words |
|---|---|
| any value | `type`, `format`, `default`, `enum`, `const`, `allOf`, `anyOf`, `oneOf`, `not`, `if`/`then`/`else` |
| text | `minLength`, `maxLength`, `pattern` |
| number | `minimum`, `maximum`, `exclusiveMinimum`, `exclusiveMaximum`, `multipleOf` |
| list | `items`, `minItems`, `maxItems`, `uniqueItems` |
| dict | `properties`, `required`, `additionalProperties`, `dependentRequired`, `minProperties`, `maxProperties` |
| parts | `$ref`, `$defs` |
| read and not used | `$schema`, `$id`, `$comment`, `title`, `description`, `examples`, `deprecated`, `readOnly`, `writeOnly` |

Every other word is refused.

- **No `type` given:** the words say it (`minLength` a text, `properties` an object). Words of two types together are an error. With only words for any value (`enum`, `const`), the field takes any value.
- **The short form** takes a type's name for each field (text, number, bool, date, datetime, time, duration, guid, binary, image, sensitive, and no other, 31), a list (`list of text`) or fields of its own (`{address: {street: text}}`). None is required. A type may be a file there too (`{address: address.schema.json}`).
- **`default`** fills a field that wasn't sent (in json schema it is only a note). The field is then there like any other: it exists, it is written out, and `required` is satisfied. It is made by the field's own type, and one that breaks the field's own rules is an error in the file. Inside an address that wasn't sent, nothing is filled.
- **`integer`** is a whole number as large as `long` holds, since services send times in milliseconds. `42.0` is one, `42.5` isn't.
- **A text field** takes a text, a number or true/false (42 becomes "42"). A secret there is a problem too, until the file says `"format": "sensitive"` (27). A dict or a list sent there is a problem, never its json.
- **`enum`, `const`, `uniqueItems`** compare letters as written, capital and small apart, as json schema does.
- **`format`** takes the standard names (`date-time`, `date`, `time`, `duration`, `uuid`: plang's types; `email`, `uri`: texts that are checked) `sensitive`, and a content type (`image/gif`, `text/md`); no other word (31). A `uri` stays a text: a `url` value would fetch its page when it's written. The text rules look at the text as sent, then the format makes the type. An image's text is the image itself, in base64, never a file's name; since data that is sent never names something for the app to open (30).
- **`anyOf`, `oneOf`** become the first type in the list the value fits. `not` only refuses.
- **`if`, `allOf`, `anyOf` and `dependentRequired` on a dict** first settle which parts apply to this value. The dict makes its fields from all of them, and only then leaves out what none names.
- **`$ref`** is a file, from the schema's own folder, or `#/$defs/line`, which is called `line`. A web address is refused: reading a schema never makes a request. The files a file names are read first and built together, so two that name each other work.

### The error

One `ValidationError` (`error/ValidationError.cs`, exists), 400. Each problem is a `field` (`items[2].count`), a `rule` (the schema's word) and a `message`.

- **Nothing in it says what was sent**, neither the message nor what caused it: it could be a password. A type's own refusal does say it ("Cannot parse 'abc' as date"), so a field its type refuses says what it must be instead ("must be a date, like 2026-12-24").
- All problems at once, 100 at most, and the message then says there are more.
- **A value that can't be read** (an http answer whose json is broken) isn't a value that doesn't fit: the step answers the read's own error, and the variable is as it was (28).

### A later write

`set %form.age% = 12` and `add %line% to %order.items%` check what is written, the field or the row, by its own type. A required field can't be emptied. A field the schema doesn't have is refused.

The rules about the whole (`if`, `anyOf`, `dependentRequired`, the counts) are checked when the whole is made, not at each write. Checked at each, two fields that depend on each other could never be set one after the other. `validate %form% as createUser.schema.json` after them checks the whole again: `as` a schema always checks, also a value that has it (43). A change that nobody checked never keeps the schema.

### Kept, and sent

Plang's own store and a snapshot write the type with its schema's file: `{"name": "dict", "schema": "/users/createUser.schema.json"}`. The short form writes its fields, as a step holds them (18); that much is stage 1's, since a `.pr` is written in the store's view. Every other view writes nothing about it. Reading it back checks nothing, and doesn't open the file until somebody asks for something that only the file can answer, such as a field that isn't there. It opens a file it has read before or one the app may read without asking, and no other (123). A file deleted since is an error then.

Data from somebody else never says its own type: json that looks like plang's form is plain data (123).

### The file

Its name ends in `.schema.json`, and it is found from the goal's folder, as every file a step names. It is read with the program's own permission. One that is no schema, or has a broken one, is the step's error, with the word and the place, and nothing else of what's in the file. It may have any name. One named as a type of plang's own (`event.schema.json`) goes by its whole file name, and the word alone stays plang's (73).

## The stages

Each is red tests, coder, codeanalyzer. The builder builds the goals.

| Stage | What | Traces to |
|---|---|---|
| 1 | **A file is a type.** Fields with their types, `required`, nested objects and lists, the short form, `as list of`, `as dict of`. All problems in one error. Its name, `!type`, `is`. A missing field is empty, an undefined one an error. `exists` and `set default`. The LLM is taught what a step that wants data to fit a schema means, however it is said: `as createUser.schema.json`, `validate %data% as …`, which sets `%data%` to itself as that type (39). By the action's notes and examples; no code reads the step's text (44) | the agreed shape, 2, 4, 5, 10 |
| 2 | **The rules**, all in the table, with `$ref` | 1, 9 |
| 3 | **A later write** is checked | the agreed shape |
| 4 | **Missing is an error for all data.** `if %user.phnoe% is empty`, `%price[product]%`, `%items[5]%`, an option (`git push %user.branch%`), a call's parameter: not in the data and not defined stops the step. The error gives the ways out: `if variable … exists`, `set default … to empty`, a schema. A filter on rows (`where phone is empty`) names no variable and stays as it is, and `{{ name }}` in a page prints nothing | 2 |
| 5 | **Kept and sent** | 8 |
| 6 | **The llm step's `schema`** is the same schema. The answer is made that type. When it doesn't fit, the llm is told the problems and asked again, by the retry that exists (`Limit.retry`, `OpenAi.cs`). A file is sent as it was written, with its descriptions, and the short form as json schema (76). A schema in free words is sent and not checked. `write to %review% as review.schema.json` on an llm step means the same as `schema: review.schema.json`: the LLM that builds the step puts it on the llm action (taught, 44). The llm makes the value, and the set only names it (168) | 7, 33 |
| 7 | **A sensitive field** (`sensitive` is merged) | 6 |
| 8 | **The build stops** on a schema's file that is missing or broken (115), and on a field the schema doesn't have, on the walk that follows variables through a goal (`goal.step.list.Scope`). Left to the run: no schema, a goal handed the variable, the steps after a `call`, a field only some of an `anyOf` have | 3 |

Stage 4 can break programs that work today, so it's measured first: the test designer lists which of our own goals and tests read a field that may be missing.

## What must hold

- **Cost only with a schema.** A dict or a list without one does the same work and allocates the same as today. With one, each field and row is walked once. The bench decides.
- **Stage 4 answers where the field is read** (`variable.Get`, 102): one place, nothing read twice, and a path that calls a method is called once. A variable never set is told before the action starts, as today.
- **Every place that makes a type again keeps its schema.** Lost, the check is silently skipped. A test for each: `type.list[type, context]`, `Kinded`, `Same`, `Equals`, `Is`, `Identify`, a list's element, and the shortcut in `variable.set` that keeps a value already of the type.
- **A sub app over the same folder** takes the schemas its maker has read, as it does goals (`origin/this.cs`, `Goal`), and reads no file again.
- **A `sensitive` or wrong value never shows** in an error, a trace or a log because of a check.
- **Data from outside can't stall it.** Patterns run with `NonBacktracking`, and one it can't take is an error in the file. `uniqueItems` doesn't compare every pair. A type that names itself inside an `anyOf` must not double its work at each level of the data: within one check, each answer for a value and a type is kept. Data nested deeper than 64 is refused.

Security goes over the last two when stage 2 is done.

## Goes away

- `OpenAi.MapPlangTypeToJsonSchema` and `BuildParamSchema` (`module/llm/code/OpenAi.cs:720-774`), a switch on type names: the schema's own writer, beside its reader, says a type as json schema (stage 6, 76). The rest of that file's helpers wait for the provider work, as told to Ingi.
- In `variable.set`: the two comparisons of a type's name and kind by hand (`Start`), which would take a plain dict for a createUser. The type answers.
- In `Operator` (`data/Operator.cs`): a missing left side answering false for a step's own variable (stage 4). A filter keeps it.
- The tests that pin the old answer for a missing field, named by the test designer before stage 4.

## The patterns (`Documentation/v0.2/obp-patterns.md`)

| Pattern | Here |
|---|---|
| saved data maps by a view | the view writes the schema; no dict of it is built |
| a type per kind, decided at birth | a rule is a class, picked once, when the file is read |
| the value answers | the dict answers a missing field, the type its fields, the rule its problem |
| one door | every value is made in `type.Make`, so every value is checked there |
| the first asker loads it | the file at the step that reads its `Type`; a kept type's file at the first missing field |
| one question, one answer | `exists` and `set default` ask the variable; `is` asks the type |

## In plang

```
%form!type%                       createUser
%form.phone%                      the field
%!error.validation.list%          the problems
%!error.validation.list[0].field%
```

In the code: `type/schema/` (the schema, its reader, `list/`), `type/rule/` (what every rule is), and the rules under `type/item/{text,number,list,dict}/rule/` and `type/item/rule/`; `error/validation/`.

## What the locked core gets (Ingi's yes, 2026-12-24, decision 16)

**What a program sees**

| New | What for |
|---|---|
| `as createUser.schema.json`, `as {name: text}`, `as dict of number` | a type may be a file, a list of fields, or a dict of one type |
| `%!error.validation.list%` | the problems |

**Only in the code**

| New | What for |
|---|---|
| `type.Schema` | the one new fact of a type |
| `type.IsSelected`, `type.Select` | a type is loaded when asked for, as a goal is |
| `schema` in a type's written form | how the store and a `.pr` keep it |
| ~~a hook on `View`~~ | not needed: `Schema` is tagged `[Store]` (26) |
| the app's list of schemas, internal, on the type list | each file read once |
| a dict's element type | `dict of number`, as a list has |
| ~~an internal member on `variable`: is it there?~~ | not needed: `IsInitialized` (35) |
| `null` answers its type's fields | `%form.address.street%` when the address wasn't sent |
| `data.NotFound` with a type, `data.IsUnsent`, both internal (47, Ingi's yes 2026-12-25) | a field the schema has that wasn't sent, told from a name nobody defined |
| `type` compared with a text, an override (52, Ingi's yes 2026-12-26) | `if %form!type% == "createUser"` |
| `kind.Coin(type)` instead of `kind.Coin(name)` (60, Ingi's yes 2026-12-26) | a list or a dict of a type is made in one place, which asks the closed list |
| `item.Retype(type)`, internal (61, Ingi's yes 2026-12-26) | a value holds its schema's type, with no line for it in each type |
| `Is(name, context)` instead of `Is(name, types)`, on `data` and `item` (75, Ingi's yes 2026-12-26) | the value itself answers `is <word>`, in one place |
| internal members on `type` (`IsShaped`, `IsNested`, `Takes(value)`, `Element`, `Field(name)`, `Unshaped`), on a list's kind (`Element`), on `dict` (`Remove(key)`) and on the variable's step (`Asked`, `Placed`, `Runs`) (110, Ingi's yes 2026-12-26) | what a type with a schema knows of what is in a value, and what a write asks |
| `error.detail`, a dict, instead of `error.details` (115, Ingi 2026-12-26) | a singular name |
| `json.IsRow(JsonElement)`, internal (157, Ingi's yes 2026-12-26) | a restore asks whether a record is a kept row of what it has parsed already, and writes no text of it to ask |
| `Hop.Of(type)`, internal, on the variable's step (193, Ingi's yes 2026-12-26) | the build asks each part of `%form.address.street%` which type it leads to, and reads nothing |
| `IScope.Scope()` answers an error or null, where it answered nothing (193, Ingi's yes 2026-12-26) | a schema's file that is missing or broken stops the build at its step |

**Five more, found by the auditor after they were built (243). Ingi's yes, 2026-12-27 (245):**

| New | What for |
|---|---|
| `base64.Takes(type)`, public | `%picture% as base64` gives the image's bytes as text: base64 says that it takes an image, as `file` and `url` say that they take a path |
| `variable.Known`, internal | the build knows what `%item%` is in `foreach %order.items%`, and stops at `%item.nme%` |
| `json.IsRow(item)`, internal | a dict that has the fields `type` and `value` is still that dict when it's read back from the store |
| `Hop.Field`, `Hop.Put`, seen by a variable's own steps only | `%form.email%` and `%form["email"]%` ask for, and write, the same field in one place |
| `Hop.Place`, virtual, seen by a variable's own steps only | an error says where: `address.street`, or `[2].street` in a list |

The surface golden stops the build until each is pinned. The re-pin names the decision: 16, 47, 52, 60, 61, 75, 110, 115, 157, 193 or 245. Anything more on a locked surface comes to the architect first.
