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


**The review's fixes (39-43)**
- A schema's file is named only by the step itself. The name is judged in `type/schema/field/this.cs` `Named`, where the file would be opened, after its variables are filled in. The guard that looked at the type before that is gone.
- `type/serializer/Reader.cs`: a `name` or a `kind` with a variable in it is filled in when the step runs; before, `{name: "list", kind: "%t%"}` checked nothing. `strict`, `template` and `kind` beside a schema or a file are refused by name.
- `as` a schema always checks, also a value made by it before: a field may have been set since.
- `type/this.cs` `SameShape`: two types are compared all the way in.
- `type/list/this.cs`: an app makes nothing of schemas until a step asks for one; a sub app asks its maker's.
- The words a value must be are one constant table with the types a field may have.
- The walk writes a problem's place only when it tells one, and fills a dict once. Release: 2.2 KB for a row of five texts. A number made from a text is 0.8 KB more, the number's own cost with or without a schema.
- `Data<T>.IsSelected` is as on runtime2.


**The names (c)**
- A type read from a schema's file goes by the file's name: `%form!type%` is `createUser`, a list of them `list<createUser>` (`type/this.cs` `Face`).
- `%x% is createUser` and `%x% is createUser.schema.json` are answered by `schema.list.Is`. A word no type, kind or file answers to is still an unknown type (15). `is dict` stays true too.
- A file whose whole is one value (a number, true or false, a plain list) names it as well: `number`, `bool` and the walk make the value again as the declared type. What math works out of such a number is a plain number.
- A type is read as written by one object for the read (`type/schema/field/this.cs`), which holds who wrote the whole and where it stands (45).


**The field that wasn't sent (d)**
- `type/schema/this.cs` `Unsent`: a Data nobody gave (`IsInitialized` false) that holds a null of the field's type. `Unknown`: the error for a name that is no field, naming the schema.
- The dict asks them in its `Get` and its `Field`, and `null` in its `Get`, so `%form.address.street%` is empty when no address was sent and `%form.address.stret%` stops.
- `exists` and `set default` are as they were.


**After the reviews (48, 49)**
- The word after `is` is looked for on the disk only when the step wrote it: its operand is the build's own bytes with no variable in it (`Operator.IsType`). Any other word names what the value is, or a file that was read, else `UnknownType`.
- A file found by going through the app's folders is remembered by its name, and looked at (`Stat`), not searched for, the next time.
- `NaN`, and a number with no end, is no number to a schema (`type/schema/make/this.cs`). A plain `as number` takes them as before.


**A field that wasn't sent, told by `data` (47, Ingi's yes)**
- `data.NotFound(name, type, context)` is a miss born with its field's type, `item` too; `data.IsUnsent` answers whether a Data is one. Both internal.
- The walk (`Hop`, `Variable`), `variable.Unreached`, `data.Settle`, `data.Given` and `View.Settle` ask `IsUnsent`; none tests the type itself.
- A field that may hold any value (`"extra": {}`) is empty when it wasn't sent.


**The unsent field, asked in one place (50)**
- Whether a field wasn't sent is asked of the data that was read (`IsUnsent`). `variable.Unreached` only says why a name reached nothing, so `%form.items.first().note%` is empty too, and nothing is walked twice.
- A method on an empty value says the value is empty.
- A type held in a variable keeps a `kind` that is itself a type (`type.Create`); a kind that is neither a name nor a type stops the step.


**Stage 2, part 1: the words about one value**
- A rule is a class under the type it is about (`type/item/{text,number,list,dict}/rule/`, `type/item/rule/` for any value), made when the file is read. `Check(sent, made, make)` tells the walk; the walk (`schema/make`) asks each rule of a value's type after the value is made.
- The reader (`schema/serializer/Reader.cs`) knows whose each word is, so a schema with no `type` gets it from its words, and a word of another type is refused.
- `format` makes the field's type; the text rules look at the text as sent. An image is made of its own bytes, never of a file's name.
- `enum`, `const` and `uniqueItems` compare by `type/rule/same.cs`: letters as written. `multipleOf` divides the digits as written, not the double.
- `pattern` runs with `NonBacktracking`, and its `$` is the text's end.
- `additionalProperties` that is a schema is the dict's element kind, beside its fields.
- A value that is the type already is born again holding a schema's type (date, time, datetime, guid, duration, sensitive, image), so a file of one value keeps its name.
- An integer larger than any decimal compares with a decimal, where it overflowed (`number/this.Equality.cs`).

**Next:** stage 2 part 2: `$ref`, `$defs` and `allOf` (46), with one place that makes a list or a dict of a type (51); then part 3: `if`, `anyOf`, `oneOf`, `not`, `dependentRequired`.
