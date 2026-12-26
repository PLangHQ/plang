# security — schema

**Version:** v9. **PASS**, at 316063c7a (stages 1 to 7 and the event on a type).

**What this is:** types made from `*.schema.json` files, and an llm step whose answer is made such a type. A field marked
`sensitive` shows as `****`.

**Done:** v7 found a stack overflow in a schema that asks about itself; v8 saw it fixed. v9 ran the llm step's secrets,
the schema file sent to the model, the model as attacker, and the type event.

**Open**
- Medium (10): `%!data%` holds the model's raw reply in an error recovery and in an event after `llm.query`.
- Low (11): a secret written as a `pattern` is sent and printed.
- Low (9): a contrived schema costs 55 KB an object.

**The pattern**
```
on.event(llm.query after) → output.write(%!data%)     shows the raw reply, not the masked answer
"format": "sensitive", "pattern": "^hunter2$"          sent to the model, printed on refusal
```

**Next:** the coder on 10; stage 8 when the codeanalyzer has passed it.
