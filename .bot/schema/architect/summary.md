# schema: the architect's log

Cut from runtime2 d200c5ae4 (the merge of `never-set`), 2026-12-24. No plan written yet: it's being talked through with Ingi, one question at a time. What was agreed before the branch was cut is in `.bot/architect/backlog.md`, "A schema is a plang type".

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

## Open

- **Where the problems of data that doesn't fit stand.** My first sketch had them in `%!error.list%`, each an error of its own. Ingi: "this would be just one error, %!error%, not sure on name of the property, error.validation.list? error.schema.list? error.cause.list?" By the code, `%!app.error.list%` is every error of the run and `%!error.list%` the ones that caused this one, but a recovery that fails is added to it too (`module/on/error.cs:132`), so it can hold one that has nothing to do with the form. My suggestion: `%!error.validation.list%`, each a `field`, a `rule` (the schema's word: `required`, `minimum`) and a `message` that never says what was sent.
- **`sensitive` in a schema** (Ingi, 2026-12-24: "should we support sensitive in the json?"). My suggestion: yes, `"format": "sensitive"`, as any plang type; the text rules (`minLength`) are checked first.
- **Hashing a sensitive value hashes its mask** (by reading, runtime2 d200c5ae4): `sensitive` has no `Pour` of its own, so `hash %password%` is the hash of `****` for every password, and `verify` answers true for any of them. plang-security runs it (asked 2026-12-24). To fix before a form's field can be sensitive.
- **No hash made for passwords:** the kinds are `keccak256` and `sha256`, both fast and unsalted. A form with a password needs one that is slow and salted. To Ingi, not for this branch unless he says so.
- **`%!error.list%` reads as every error**, as Ingi read it. `%!error.cause.list%` would say what it holds (`throw …, cause %errors%` already uses the word). A rename for a cleanup branch, his to say.
