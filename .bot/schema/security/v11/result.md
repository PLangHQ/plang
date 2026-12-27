# Stage 8 and 197, at 476ebbd22

Run in the built binary, made-up values only. 213 and 216's code was not in yet.

## 197: holds

In a recovery and in an event after `llm.query`, `%!data%` is now the previous step's answer; a refused, cut off or
wrong-shaped answer leaves no secret in it. `llm.query` cannot stream, so there is no chunk path. An event on
`http.request` still sees the reply in `%!event!data%`, as agreed for the docs.

## The field check: holds

The "has no 'x'" error lists field names and the file's path, never a `default`, `const` or `enum`. Seven schema files
with a secret `default`, `const` or `enum`, several of them broken on purpose: no value in the output or in `.build`.

## A schema file at the build: the outside is held

`../`, a `$ref` outward, a symlink, a symlink to `/dev/zero`: each asks the person, and with no answer nothing is read. A
`$ref` to itself is refused. Deeply nested json is refused.

## Medium: a chain of `$ref`s ends the process

About 1000 `$ref`s one into the next in one file (roughly 25 KB; 500 is fine) overflows the stack in
`schema/serializer/Reader.Schema`: at build, and in a running program that reads the file, where `on error` cannot catch
it. A sub app's file ends its maker's process. The `items` form does the same. 2000 files naming each other held.

```
{"$defs": {"a0": {"$ref": "#/$defs/a1"}, "a1": {"$ref": "#/$defs/a2"}, …, "a1000": {"type": "object"}},
 "$ref": "#/$defs/a0"}
```

The reader is from an earlier stage: I did not try this in v7, and passed it. **Fix:** count how deep the reader stands,
as `schema/field` does (`Deepest`), and refuse the file.

## Note

A schema's fields cost more than in proportion: 10,000 build in 5 s, 20,000 in 15 s, 100,000 (2.4 MB) not in 120 s. The
app's own file. No change asked.

## Seen, not security

A `before` event on `dict`'s `create` that writes `%!data%` during an `llm.query` now ends `ValueTooDeep` (in v9 only
`item`'s did).
