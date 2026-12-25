# schema: the coder

**Version:** v1, stage 1. Part A is done, with its review's fix (36). Part B (a), the schema and its reading, is done. Next is (b), making a value of it.

**What this is.** A step says what data should look like, and plang makes it so: `set %form% = %request% as createUser.schema.json`.

**Until (b) lands, a schema is read and checked, but no value is made of it:** `as createUser.schema.json` gives the dict as it came.

**What was done, Part A**
- `module/variable/set.cs`: a value the type hands back as it got it was not made. As text it is written by the text writer; as any other type the step stops. An image has no text, so it stops there too, and the error says `as base64`, which gives its bytes as text (36).
- The stop is in the `as` only. The birth (`type.Create`) goes on holding: a save asks image, binary and text to be born from the value and words its own refusal.

**What was done, Part B (a)**
- `type/schema/this.cs`: a schema, its fields and rules. `type/schema/list/this.cs`: the app's schemas, on the type list. A file is read by the first step that asks for it and again when it changed. A sub app has its maker's list itself, so no request reads it again.
- `type/schema/serializer/Reader.cs`: a json schema file; a word plang doesn't take is refused by name and place. `type/schema/field/this.cs`: the closed list of types a field may have, the one place both forms are read.
- `type/serializer/Reader.cs`: a type with a schema answers as it was written, and `type.Select` makes it when the step runs. Written by the step itself, what it answers is of the type `type`; only that may name a file. One a variable holds may not.
- `type/item/dict/kind/`: a dict's element kinds (`dict of number`), as the list has.
- `data/this.cs` `Data<T>.IsSelected` and the generator's build check: a slot waits for the run only when it holds a key. Every other `as` is still checked at build.
- The surface golden is re-pinned by decision 16.

```
- set %x% = %y% as {name: "dict", schema: {avatar: "file"}}   → the field `avatar`: 'file' is no type a field may have. …
- set %x% = %y% as nosuch.schema.json                         → there is no schema nosuch.schema.json: …
```

**Next:** (b) making, with every problem in one error; (c) names, `is`, `!type`; (d) the field that wasn't sent, by `IsInitialized` (35).
