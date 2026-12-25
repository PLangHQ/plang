# schema: the coder

**Version:** v1, stage 1. Part A is done, with its review's fix (36). Part B (a), the schema and its reading, and (b), making a value of it, are done. Next is (c), the names.

**What this is.** A step says what data should look like, and plang makes it so: `set %form% = %request% as createUser.schema.json`.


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


**What was done, Part B (b)**
- `type/schema/make/this.cs`: one walk over the value, each field and row read as it is made. What doesn't fit goes in one list and the walk goes on; a value that can't be read ends it with the read's own error (28). A secret in a field is a problem that shows nothing of it (27).
- `type/this.cs`: the birth sends a type that says what is in it (`IsShaped`) to the walk. Two types are the same only with the same schema object.
- `error/validation/` and its `list/`: a problem is `field`, `rule`, `message`; 100 at most, and the message says when there are more. `ValidationError.validation` holds the list.
- `type/item/dict/rule/`: `required` and `additionalProperties` each check their own rule.
- `module/variable/set.cs`: asks what came back whether it is the type, by name (38); a kind that differs is the strict check's. `made` stays: a secret the type made, and a value whose making threw, are both not the type by their own word, and only `made` tells them apart (read from the code, no test shows it).
- `StatInfo.Same`: what exists and tells neither size nor time is never the same (57b), so such a url is read each time.
- The surface golden is re-pinned by decision 16.

```
%!error.validation.list[0].field%   → age      .rule → type      .message → must be a whole number
```

**Next:** (c) names, `is`, `!type`; (d) the field that was not sent, by `IsInitialized` (35).
