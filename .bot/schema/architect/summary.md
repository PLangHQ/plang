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
