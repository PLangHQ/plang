# schema, full pass over stages 1 to 5 (179), e1eff7661

**Verdict: FAIL**, one high. Run in plang with a built binary at e1eff7661, made-up values, no key.

## F1 (high): a schema that asks about itself with `if` kills the process

```json
{"$defs": {"a": {"type": "object", "properties": {"n": {"$ref": "#/$defs/a"}},
    "if": {"type": "object", "properties": {"n": {"$ref": "#/$defs/a"}}}, "then": {}}},
 "type": "object", "properties": {"f": {"$ref": "#/$defs/a"}}}
```

`{"f":{"n":{}}}` passes, `{"f":{"n":{"n":{}}}}` is a stack overflow: exit -6, `on error` never runs. So the sender of
the data decides. Two files naming each other through an `if` die with one level:

```json
a.schema.json  {"type":"object","properties":{"n":{"$ref":"b.schema.json"}},
                "if":{"type":"object","properties":{"n":{"$ref":"b.schema.json"}}},"then":{}}
b.schema.json  the same, naming a.schema.json
```

So does a list of itself whose `if` asks inside the items. Everyday trees (`if` on a `kind`, children in `then`) are
fine. Cause, by reading and the stack: `whole.Asked` <-> `whole.Ask` (`type/schema/whole/this.cs:256-325`) makes a new
(made, asks) pair each turn, and nothing there calls `Count`. The architect has it and sends it to the coder (180).

## The other words that hold a schema

`not`, `anyOf` (both places), `oneOf` (both), `allOf`, `dependentRequired`, each naming itself: no crash, a chain of 60 and a
binary tree of 16,000 objects, valid and with a wrong leaf. 1.4 to 14 s, at most 142 MB against 73 MB idle; with the
machine at load 28, so the times are rough. Nothing grew faster than the data by these sizes.
`additionalProperties` naming itself is refused at the read (`SchemaInvalid`).

## Held

| Asked | Run | Answer |
|---|---|---|
| A sent object or text that looks like a record, in lists, dicts, unions of a schema, kept in a snapshot and resumed | yes | Same before and after, by what is written and what is sent. Plain dicts and texts; no goal ran, no file read, no variable read |
| A schema claimed by another app, in a signed message: on a row, as a list's kind, as fields, as a file's name, a web address, a path out of the app, as a `type` value | yes | The read fails every time (`typed`: an empty value). No request was made |
| What a failed check says of what was sent: 26 refusals, also a later write and an added row | yes | No sent value in message, detail or `%!error%`. Field names are said |
| Data alone stalling a check: `uniqueItems` to 100,000, a pattern on 3 MB, a `uri` of 3 MB, 400,000 wrong rows, 400,000 unknown names | yes | Linear; the slowest 16 s (400,000 wrong rows) under load |
| A kept value's address | read | Only a `.schema.json`; read only where the app may read without asking, else what was already read (`schema/list/this.cs:91-101`). Another app can't write one |
| A kind made by the first who asks, two at once; a path's name as the app's text (79b1c3747, a1ef50b7c) | read | `CompareExchange`, one winner, making it has no side effect |

## Low, and for stage 7

- With `if`, `then` and `else` all naming the node, 60 levels answers `ServiceError | Collection was modified`. The
  same code as F1.
- Today a sensitive field's `enum` or `const` is listed in the error (`f must be a`). 77 says not to; stage 7.
