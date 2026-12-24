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
