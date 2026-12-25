# schema: the coder

**Version:** v1, stage 1. Part A (what needs no schema) is done; Part B (the schema) waits for the architect's answer on its shape.

**What this is.** `as` a type a value can't be made used to change nothing, silently, for a dict, a list or a record. A schema asks the same door, so it had to say no first.

**What was done (Part A)**
- `PLang/app/module/variable/set.cs`: a dict, a list or a record that the type hands back as it got it was not made. As text it is written by the text writer; as any other type the step stops.
- `PLang/app/type/serializer/Reader.cs`: a word a written type doesn't have is an error that names it.
- The stop is in the `as` only. The birth (`type.Create`) goes on holding: a save asks image, binary and text to be born from the value and words its own refusal. So does the build (`type.Make`): a list option given one dict is a list of one, made when the option is read.
- Decision 32: three tests said what this replaces.

```
- set %n% = {"a": 1} as number     → cannot make a 'number' from a dict value
- set %t% = {"a": 1} as text       → {"a":1}, a text; with a secret inside, a secret that shows ****
```

**Next:** Part B. A type held in a variable (`as %t%`) still drops a word it doesn't know (`type.Create` from a dict): done there.
