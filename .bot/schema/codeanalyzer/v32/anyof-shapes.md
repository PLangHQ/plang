# Finding 1: the nine shapes (212)

Each: the schema file, the value made as it (`variable.set(Name=%form%, Value=…, Type="x.schema.json")`), and the path the run
reads and the build at 4daa5ff09 refuses. A write to the same path is refused the same way. `base.schema.json` is:

```json
{"type":"object","properties":{"street":{"type":"string"},"geo":{"type":"object","properties":{"lat":{"type":"string"}}}}}
```

1. **The second option fits** — `%form.pay.iban%`, value `{pay: {kind: "k", iban: "i"}}`
```json
{"type":"object","properties":{"pay":{"type":"object","properties":{"kind":{"type":"string"}}}},
 "anyOf":[{"properties":{"pay":{"properties":{"card":{"type":"string"}},"required":["card"]}}},
          {"properties":{"pay":{"properties":{"iban":{"type":"string"}},"required":["iban"]}}}]}
```
2. **Told apart by a const** — `%form.pay.iban%`, value `{kind: "bank", pay: {iban: "i"}}`
```json
{"type":"object","properties":{"kind":{"type":"string"},"pay":{"type":"object","properties":{"kind":{"type":"string"}}}},
 "anyOf":[{"properties":{"kind":{"const":"card"},"pay":{"properties":{"card":{"type":"string"}}}}},
          {"properties":{"kind":{"const":"bank"},"pay":{"properties":{"iban":{"type":"string"}}}}}]}
```
3. **`anyOf` under `then`** — `%form.pay.card%`, value `{k: "y", pay: {card: "c"}}`
```json
{"type":"object","properties":{"k":{"type":"string"},"pay":{"type":"object","properties":{"kind":{"type":"string"}}}},
 "if":{"required":["k"]},"then":{"anyOf":[{"properties":{"pay":{"properties":{"card":{"type":"string"}}}}}]}}
```
4. **`then` under `anyOf`** — `%form.pay.card%`, value `{pay: {card: "c"}}`
```json
{"type":"object","properties":{"pay":{"type":"object","properties":{"kind":{"type":"string"}}}},
 "anyOf":[{"if":{"required":["pay"]},"then":{"properties":{"pay":{"properties":{"card":{"type":"string"}}}}}}]}
```
5. **On rows** — `%form.items[0].extra%`, value `{items: [{name: "n", extra: "e"}]}`
```json
{"type":"object","properties":{"items":{"type":"array","items":{"type":"object","properties":{"name":{"type":"string"}}}}},
 "anyOf":[{"properties":{"items":{"items":{"properties":{"extra":{"type":"string"}}}}}}]}
```
6. **In a row** — `%form.items[0].pay.card%`, value `{items: [{pay: {card: "c"}}]}`
```json
{"type":"object","properties":{"items":{"type":"array","items":
  {"type":"object","properties":{"pay":{"type":"object","properties":{"kind":{"type":"string"}}}},
   "anyOf":[{"properties":{"pay":{"properties":{"card":{"type":"string"}}}}}]}}}}
```
7. **A field of the file built on** — `%form.home.zip%`, value `{home: {zip: "1"}}`
```json
{"type":"object","properties":{"home":{"$ref":"base.schema.json"}},
 "anyOf":[{"properties":{"home":{"properties":{"zip":{"type":"string"}}}}}]}
```
8. **Two levels down** — `%form.a.b.d%`, value `{a: {b: {d: "d"}}}`
```json
{"type":"object","properties":{"a":{"type":"object","properties":{"b":{"type":"object","properties":{"c":{"type":"string"}}}}}},
 "anyOf":[{"properties":{"a":{"properties":{"b":{"properties":{"d":{"type":"string"}}}}}}}]}
```
9. **`additionalProperties` refined** — `%form.zz.c%`, value `{a: "a", zz: {b: "b", c: "c"}}`
```json
{"type":"object","properties":{"a":{"type":"string"}},"additionalProperties":{"type":"object","properties":{"b":{"type":"string"}}},
 "anyOf":[{"additionalProperties":{"properties":{"c":{"type":"string"}}}}]}
```

Controls that must keep stopping: `%form.pay.stret%` where no option names `pay`; `%form.phnoe%`.
Note on 9: the line tried in report.md removed this one too, though `zz` is not a declared field; check it against the mend.
