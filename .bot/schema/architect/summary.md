# schema: the architect's log

Cut from runtime2 d200c5ae4 (the merge of `never-set`), 2026-12-24. The plan is `plan/start.md`, written the same day. Ingi said yes to its additions to the locked core the same day (16). Next: the test designer writes stage 1's tests from `plan/test.md`. What was agreed before the branch was cut is in `.bot/architect/backlog.md`, "A schema is a plang type".

## What this is

plang can't tell a typo from a field a service left out unless the program says which fields there are. A schema says it: a json schema file, or `{name: text, phone: text}` in the step, read into a plang type.

```
- set %form% = %!user.data% as createUser.schema.json
- insert into users, name=%form.name%, phone=%form.phone%
```

## Decisions

| # | Decision | Whose |
|---|---|---|
| 1 | A schema holds conditions, the standard json schema way (`if`/`then`/`else`). It holds no calculation and no rule that compares two fields: those are steps after the set. Why: the file is read at run, not built, so there is no builder to understand an expression in it; a schema can come from someone else, so it describes data and never runs anything; a total is something the program makes, not something it was sent | Ingi, 2026-12-24: "yes" |
| 2 | One rule for a field and a lookup: defined and missing is empty, not defined and not in the data is an error, in every step. So `%price[product]%` with no such key, and `%items[5]%` past the end, stop the step and name what isn't there; `if variable %price[product]% exists` asks. A dict where a missing key is normal is defined as one that takes any name (`as dict of number`; json schema's `additionalProperties` with a type), and a missing key of it is empty | Ingi, 2026-12-24: "yes" |
| 3 | The build stops on a field the schema doesn't have (`%form.phnoe%` after `set %form% = … as createUser.schema.json`), in the branch's last stage. It goes on the walk that already follows each variable's type through a goal's steps (`goal.step.list.Scope`, a store nothing runs in). Left to the run, since the build can't be sure: data with no schema, a goal handed the variable by another, the steps after a `call` (the called goal can put something else in the variable). A goal whose steps haven't changed isn't built again, so a field taken out of the file later is caught at run | Ingi, 2026-12-24: "yes, don't understand how you will do this, but most def a good thing to do" |
| 4 | A type from a file is called by the file's name: `createUser.schema.json` is `createUser` (`%form!type%` prints it, `if %form% is createUser` asks it). It's still what it is made of: a `createUser` is a dict, a `phone` (`phone.schema.json`) a text, and everything a dict or a text does works on it. The short form (`{name: text, phone: text}`) has no file, so it's a dict that knows its fields | Ingi, 2026-12-24: "yes" |
| 5 | Data that doesn't fit is one error, and its problems are in it: `%!error.validation.list%`, each a `field` (where it is, `items[2].count`), a `rule` (the schema's word: `required`, `minimum`, `pattern`) and a `message` (a short English sentence). The message never says what was sent: it could be a password. A problem is no error of its own, and not in `%!error.list%`: that holds what caused the error, and a recovery that fails is added to it (`module/on/error.cs:132`) | Ingi, 2026-12-24: "this would be just one error", then "yes" to the name |
| 6 | A field can be `sensitive`: `"format": "sensitive"`, where every plang type goes. The text rules (`minLength`) are checked first, then it's made one | Ingi's idea, 2026-12-24 ("should we support sensitive in the json?"); the form is the architect's, told to him |
| 7 | An llm step's `schema` is the same kind of schema: the answer is made that type, so `write to %result%` needs no `as`, a field left out is empty, and the build knows the fields. When the answer breaks a rule, the llm is told the problems and asked again, by the retry its own validation already has (`Limit.retry`). It takes a file too (`schema: review.schema.json`). A schema in free words is sent and not checked, as today. A stage of its own. This replaces what the backlog's entry says, that `llm.query` keeps its `Schema` for the model only | Ingi, 2026-12-24: "yes" |
| 8 | The type stays inside the app. A file, an http request, another plang app and `write out` get the plain data, with nothing about `createUser`. plang's own store and a snapshot keep the type with the data, so a resumed program still knows the fields. Whoever reads the data says `as createUser.schema.json` again, and that's when it's checked: a file can be changed by hand, and data that calls itself a `createUser` isn't one for that | Ingi, 2026-12-24: "yes" |
| 9 | The words taken: those agreed before the branch, with `allOf` (json schema allows one `if` in an object, so a second condition goes there), `dependentRequired`, `anyOf` and `oneOf`. For the last two, the first type in the list that the value fits is the one it becomes, so the strictest goes first: `"5551234"` with number before text is a number, `"555 1234"` a text. With named types (`card`, `bank`) a program asks `if %order.payment% is card`. The build knows the field is one of them: it stops on a field none of them has and leaves one that only some have to the run. `oneOf` works as `anyOf`, a fifth difference from json schema, where a value that fits two is an error. "A text or empty" is `"type": ["string", "null"]`. `not` is taken too: it only refuses, and never decides the type. A word plang doesn't know is an error that names it and where it stands | Ingi, 2026-12-24: the order decides is his ("what if any of, oneof decides the type as ordered"), then "yes"; `not` is his too ("why leave out "not"?", then "yes"). The architect had suggested leaving the three out |
| 10 | Two files may have the same name: `if %row% is line` is true for a type from any `line.schema.json`, `if %row% is orders/line.schema.json` only for the one from that file. The step that sets says which file it means, so finding it is never unclear. A file named as one of plang's own types (`text.schema.json`) is refused, saying so | Ingi, 2026-12-24: "yes" |
| 11 | A schema is one more fact of a type, beside kind, `strict` and `template`. Not a kind (a number's kind is its precision, a text's its format) and not a class of type (a createUser is a dict). A type written as a file is chosen the way a goal is, when the step asks for it | the architect's, for Ingi's yes with the additions |
| 12 | A later write is checked by the type of the field or row written. Rules about the whole (`if`, `anyOf`, `dependentRequired`, the counts) are checked when the whole is made: checked at each write, two fields that depend on each other could never be set | the architect's, to tell Ingi |
| 13 | `integer` holds what `long` holds. A number sent for a text becomes the text, a dict or a list sent there is a problem. `enum`, `const` and `uniqueItems` compare capital and small apart. A `uri` stays a text | the architect's |
| 14 | A field's own type never explains a refusal, since its words quote what was sent. The problem says what the field must be | the architect's, from decision 5 |
| 15 | `is createUser` on any other value: the word is known when the app has a file of that name anywhere, so the answer never hangs on what ran before | the architect's, from decision 10 |
| 16 | The additions to the locked core, as listed last in `plan/start.md` | Ingi, 2026-12-24: "2 and 3 I agree" (the list was question 2) |
| 17 | `default` in the file fills a field that wasn't sent, a sixth difference from json schema, where it is only a note | Ingi, the same answer (question 3) |
| 18 | How a step holds a type with a schema, in formal and in the `.pr`. A file is the type's name, as written: `Type="createUser.schema.json"`. A list or a dict of one is what it is today, `{name: "list", kind: "order.schema.json"}`, `{name: "dict", kind: "number"}`. The short form's fields go under `schema`: `as {name: text, phone: text}` is `Type={name: "dict", schema: {name: "text", phone: "text"}}`, and a field's type is written as any type is, so one inside has a `schema` of its own. It is the form the store keeps, so there is one reader. Why: written straight, `{name: "text", phone: "text"}` is read as the type text, and `phone` is dropped (the test designer, run). What the developer writes doesn't change | the architect's |
| 19 | A type written with a word types don't have (`phone` above) is an error that names it. Today it is skipped, so a builder's mistake would quietly make a text | the architect's |
| 20 | Until stage 2 a rule's word (`minLength`, `minimum`, `format`) is refused as one plang doesn't know, never skipped. Stage 1's tests use a file without them | the architect's; `test.md` had said the whole file, my mistake |

### Replaced decisions

| What | By | Now |
|---|---|---|
| the backlog's "`llm.query` keeps its `Schema`, which is sent to the model" | 7 | the answer is made that type and checked |
| the backlog's "expressions in a schema … Nothing decided" | 1 | conditions, no calculation |
| the architect's leaving out `anyOf`, `oneOf` and `not` | 9 | all three are taken |

## Open

- **Hashing a sensitive value hashes its mask:** has a branch of its own, `sensitive`, cut from runtime2 the same day. It merges before this one's stage with sensitive fields. Its rule meets this one's: a step that sends or hashes a whole `%form%` with a sensitive field stops and names the field.
- **No hash made for passwords:** the kinds are `keccak256` and `sha256`, both fast and unsalted. A form with a password needs one that is slow and salted. To Ingi, not for this branch unless he says so.
- **`%!error.list%` reads as every error**, as Ingi read it. `%!error.cause.list%` would say what it holds (`throw …, cause %errors%` already uses the word). A rename for a cleanup branch, his to say.
