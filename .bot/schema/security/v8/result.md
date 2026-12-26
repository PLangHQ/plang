# F1 again, at e9d660913 (the fix is 2eb8bb5dc) — PASS

Run in plang, built at e9d660913. The fix's code was not read.

- Every case that overflowed now ends: the `if` cases at 1, 2, 3 and 60 levels, the two files naming each other at 1, 2, 5
  and 30, and the list asked inside its items at 1, 2, 4 and 30. `if`+`then`+`else` at 60 no longer answers
  "Collection was modified". The other trees still pass.
- **Many sets** (generated files, types with `if`s asking into each other): 3 types or more are refused `SchemaInvalid`
  ("more than 1000") in 2 to 7 s and about 100 MB, up to a 233 KB file.
- **Secrets:** a secret's `enum` and `const` say "isn't what the file allows". Two equal secrets fail `uniqueItems` and no
  value is said.
- **Json nested too deep** (200,000 arrays or objects, an unclosed 3 MB, deep at the end of 3 M rows): `MaterializeFailed`,
  at once.

## Low: a file under the limit can cost 55 KB an object

A 1 KB file of two types, each with two `if`s asking into the other (`gen11`, below), is accepted:

| Objects sent | With the `if`s | The same without |
|---|---|---|
| 364 | 6 s, 107 MB | 2 s, 73 MB |
| 3,280 | 15 s, 258 MB | 2 s, 77 MB |
| 9,841 (about 80 KB of json) | 29 s, 628 MB | 2 s, 83 MB |

It grows in step with the data, under load (17 to 45), so the times are rough. It takes a file no one is likely to write:
a list or a tree with one `if` costs at most twice the memory of the same without, at 40,000 objects. Not worth holding
the branch.

```json
{"$defs": {
 "d0": {"type":"object","properties":{"p0":{"$ref":"#/$defs/d1"},"p1":{"$ref":"#/$defs/d1"},"p2":{"$ref":"#/$defs/d1"}},"allOf":[
   {"if":{"type":"object","properties":{"p0":{"type":"object","properties":{"p0":{"$ref":"#/$defs/d1"}}}}},"then":{"type":"object","properties":{"p0":{"$ref":"#/$defs/d1"}}}},
   {"if":{"type":"object","properties":{"p1":{"type":"object","properties":{"p1":{"$ref":"#/$defs/d0"}}}}},"then":{"type":"object","properties":{"p2":{"$ref":"#/$defs/d1"}}}}]},
 "d1": {"type":"object","properties":{"p0":{"$ref":"#/$defs/d0"},"p1":{"$ref":"#/$defs/d0"},"p2":{"$ref":"#/$defs/d1"}},"allOf":[
   {"if":{"type":"object","properties":{"p2":{"type":"object","properties":{"p2":{"$ref":"#/$defs/d0"}}}}},"then":{"type":"object","properties":{"p1":{"$ref":"#/$defs/d1"}}}},
   {"if":{"type":"object","properties":{"p1":{"type":"object","properties":{"p0":{"$ref":"#/$defs/d1"}}}}},"then":{"type":"object","properties":{"p1":{"$ref":"#/$defs/d0"}}}}]}},
 "type":"object","properties":{"f":{"$ref":"#/$defs/d0"}}}
```

Data: `{"f": …}`, every object holding `p0`, `p1`, `p2`, the leaves `{}`, 8 deep.
