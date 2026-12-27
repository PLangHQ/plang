# schema: the coder

**Version:** v1. Stages 1 to 8 are written and mended after their reviews (to 221). Next are the reviews of the last commits.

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

**Stage 2, part 2: `$ref`, `$defs`, `allOf`, and how schemas are put together (46, 81, 84 to 91)**
- `schema/file` is one file as read, with the types it says and the files it names; `schema/file/place` is where in a file something is said, and refuses there.
- `schema/whole` puts schemas together: one schema for each set of them (`_both`), so reading ends; more than 1,000 sets is an error in the file.
- `schema.All`: every written schema a value of it is one of, each once. `Is` asks that list. `schema.Nullable` says a row may be null.
- `schema.Written` holds what a file wrote of a field and the field can't tell (whether it said anything of null, its default as written), for a schema that builds on it, read now or later.
- A dict refuses a type it can't be of in its kind's `Coin`, in every spelling and from outside. A C# dictionary of a class plang has no dict of is `dict` alone.
- `type.IsNested`: a list of lists is known by all of itself, and is still not walked when it is set (`IsShaped` is only "making one looks inside").

**Stage 2, part 3: `anyOf`, `oneOf`, `not`, `if`, `dependentRequired` (92)**
- `type/item/rule/choice.cs`: a rule that asks other types about the value. `rule.Part` is what the value is besides, `rule.Turn` when a rule is asked (the value itself, the parts, all of them together).
- `make.Fit` answers in a walk of its own that stands where the asker stands, and keeps each answer for a type, a value and a place while the check lasts.
- `whole.Beside` makes the type a part is asked as: it knows the value's own fields, so `then: {required: [state]}` works. For `if` and `not` two types that clash are no error, since they only ask.
- A value that parts with fields applied to has a schema with those fields; its `Said` is the file's, so two values of one file have one type.

```
"if": {"properties": {"country": {"const": "US"}}}, "then": {"required": ["state"]}
{country: "US"}   → state is required
"anyOf": [{"$ref": "card.schema.json"}, {"$ref": "bank.schema.json"}]
{iban: "IS14"}    → is bank, and %x!type% is bank
```

**Stage 3: a later write (12, 43, 95), and what followed it (94, 98)**
- A write into a value of a schema is asked at the write itself: `schema/make` `Write`, `Set`, `Add`, by the type of the field or the row. The levels above are made again and ask nothing. A refused write leaves the variable as it was, and the problem's place is the variable's path.
- `make.Emptied`: a field set to null is as one not sent. `make.Empty`: a write into an unsent field makes it as if it was sent empty.
- The core's change members drop the schema when they are called with no context, so no value says it is what nobody checked.
- Builder (98): two actions are the same when they are written the same in formal, and no row's value is asked its `ToString`.

**The rework of how parts apply (96, 97), and what a kept file holds (99)**
- Which parts apply is settled first (`make.Settle`), then the value is made once, by the one type of them all (`whole.Of`). A rule answers a type (`rule.Part`). `make.Named` and the merging of made values are gone.
- A field that two parts say is what both say, at every depth. When no value is both, the value has one problem there (`rule/both.cs`).
- `make.Look`: the value by itself, asked once and kept. `make.Opened`: a value over C#'s own dictionaries is read once in a check.
- A write asks what the file says (`Said`), never which parts applied when the whole was made. When several parts have the field, those that apply with the write in it come first.
- A row that is already what a plain `list of number` says goes in with no walk, and a list of the same joins unread.
- A schema file that is kept holds its path, its stat, its types and the files it names. What was written in it lives with the read (`list.Opened`). An open dict or list is made by `Retype`, so its entries are never copied as `Data` with the reader's context.
- A payment that says nothing but `anyOf` goes by the option it fits; one with fields or rules of its own keeps its name, and is a card too.

```
"allOf": [ {if US then x is {a}}, {if CA then x is {b}} ]     {country: "US", x: {a: 1}}  → set country = "CA", set x = {b: 2} works
"if": {"required": ["card"]}   → … to ask whether it was sent, write "card": {} in the `if`'s own `properties`
```

**Stage 4: a missing field stops the step where it is read (2, 80, 102)**
- `type/item/variable/this.cs`: `Get`, what a step's use of a variable asks, answers a miss as a failure with why. `source` and `text` ask it too, so an `if`, a call's parameter and a `foreach` all stop. `Start` still answers "nothing there" with no error, for `exists`, `set default` and a write.
- A field a schema has that wasn't sent is there, and empty: no error. An argument a tool declares and the model left out is the same (`llm/code/OpenAi.cs`).
- `error/VariableNotFound.cs`: the words. `View.Option`: a missing option stops; an unsent one is as one left out.
- What a field that only a `then` names answers (100) is one line, in `schema.Unsent`.
- Cost of a read that finds its value: none (a `set` of a plain field 12,505 B, was 12,513; the time is the same within noise).
- Not covered: an option whose failed read the action itself ignores. Seven were run and each succeeded in silence (`set default`, `terminal.start` Clean and WorkingDirectory, `goal.call` Parallel and Parameter, `timer.start` Name, `on.error` Ignore). It was so before stage 4; asked the architect.

```
if %user.phone% is empty   → %user.phone% isn't there: %user% (a dict) has no 'phone'. If it may be missing, ask first (`if variable %user.phone% exists, …`), …
```

**A later write loses nothing (103, 106)**
- `type/schema/make/this.cs` `Set`: a write to a field that a part says something of is what the first of these says that takes it and loses nothing any of them names: the file with every part that applies with the write in it; the file with one other part that names the field, each in turn; the file alone. None does: refused, naming each place that would be lost. A field no part says anything of returns before that, and costs what it did.
- A file that says no fields takes any name in a write too, until a part applies.
- `type/schema/whole/this.cs`: what only an `if` or a `not` asks about (`rule.Asks`) is a field of a value that has fields, at every depth and in rows, so a value made again is the same. Not where `additionalProperties` is said. The key of what is put together holds which part the value is, so a row doesn't hang on the rows before it.
- `Hop.Put`: a row that is what the list's rows are asks nothing. `list.IsRow` is internal for it. `dict.Set` from C# keeps a schema only when it has neither fields nor rules.
- Cost, Debug: `%n[0]%` on a list of number 18,601 → 13,256 B (a plain list 13,265); a plain field 19,689 → 19,442; a field that a part says something of 22,193 → 72,526, left so by 106.

```
%form.address% = {street, state}, country "US"   → state is kept, a `then` gives it
the same with country "IS", state "New York"     → refused at address.state
```

**What isn't there (105), and 107**
- A schema and a text answer `NotFound` for what they don't have, as a dict and a number do; `schema.Unknown` and the key `CantNavigateText` are gone. The variable alone says why, in the step's own words, for a read (`Get`) and a write (`Set`, `Ensure`, which get the miss from `schema/make`). A key read from data is never in it.
- `variable.exists` is false for what isn't there; a read that fails is the step's answer. `variable.get` stops in its own step.
- `variable.Unreached` walks up to the first step that calls something, also inside an index, and never calls it again. It asks that in three lines of its own: an internal `Hop.Runs` waits for Ingi (110).
- A write's lost places are compared ignoring case. A rule answers `Reads` (`format`) and `Closes` (`additionalProperties`), so nothing compares `Word`.
- **Red by ruling:** 8j, `set %n[0]%` on a list of number costs 2,967 B more than on a plain list (bound 1,000). `list.IsRow` is private again; its answer, `type.Takes`, waits for Ingi (110).

```
if variable %form.phnoe% exists   → false
%form[%k%]%                       → %form[%k%]% isn't there: %form% (a form) has no '[%k%]'. If it may be missing, …
```

**Options that can't be read (104), ways out that work (111), the decider in halves (108)**
- 104: a program's `Clean` and `WorkingDirectory`, `set default`'s `Default`, `ask`'s `Sensitive` and a goal call's `Parameter` are read before the action does anything; one that can't be read is the step's answer.
- 111: for a value whose schema says its fields, the error says where to add one: the file's name, or "what %form% is set as" for fields said in the step. A write offers only that. A value with no schema gets the three ways as before.
- 108: `TypeSafe` halves the questions when the service answers `max_tokens_exceeded`, each half with the whole state, and sums `usage`. One question alone, or any other refusal, is the error, asked once.
- `http` keeps a refused answer's body under `%!error.details.body%`, of its content type and unread. One over 4 KB isn't kept, as it isn't in the message.

```
%form.phnoe% isn't there: %form% (a createUser) has no 'phnoe'. If it may be missing, ask first (`if variable %form.phnoe% exists, …`), or add it to createUser.schema.json.
```

**A write keeps what `as` would (112, 113)**
- `type/schema/make`: a write answers with the first way to make the whole that loses nothing sent and has no problem. When none does, it is refused and names the places. A value with no fields takes any name.
- `type/schema/whole`: what an `if` or a `not` asks about inside a field is kept there, also where the field gets its fields only from a part of its own (`item/rule/asked`).

**Ways out, bodies and names (114)**
- `VariableNotFound.Way`: ask first, always; `set default`, for a dict and null; a schema, for a dict. A schema's file is named by its path, `/sub/addr.schema.json`.
- `type.list.Mime`: a MIME no format answers to is of the format after its `+`.
- `http`: a refused body is of its content type and unread. One that isn't what it says stops where a field of it is read, as a good answer's does.
- `module/llm/decider.exchange.cs`: what the decider asks its service with, and the halving. `TypeSafe` only prepares it.
- `data/JsonString.cs` had no caller and is removed.

**What a write and a read ask (115)**
- `type.Takes(value)`: may this value be written into one of the type as it is. `Hop.Runs(context)`: does this step of a variable run something.
- `schema.Unsent`: a field that only a `then` or an `else` names is empty when it isn't there, whichever applies. What such a part says inside a field is known by that field's own type (`item/rule/outside`: `side`), put there once, when the file is read.

**The review of 112 to 114 (118 to 120)**
- `http`: the format of the content type says whether an answer is plang's. An unsigned request takes none, good, refused or streamed.
- `type/schema/whole`: a closed type gets no name added, and keeps what is asked inside its fields and rows.
- `type/schema/make`: a write counts only what the parts that apply refuse.
- `type/schema`: `Every`, `Naming`, `IsAsked`, `IsAny`, `IsClosed`, `IsSilent` and `IsChoice` are the schema's own answers.

**Rows are plang's own (123, 126 to 129, 136)**
- A row (`{type:{name}, value}`) picks a type only in a read that has a source (`IReader.Source`), and only plang's own form has one. Plain json gives none, so a sender can't pick a type. `@schema` in it is refused with `ReservedKey`.
- A snapshot keeps the row around a dict that has a row's names itself (`Json.IsRow`).

**The review of 118 to 120 (125, 133, 135)**
- `type/schema/whole`: one limit (`Most`) on all that one read, or one value, puts together, also what a `then` or an `else` says inside a field.
- A field that is one of two (`anyOf`) goes by the one it is, whatever a part that applies says of it.
- `type/schema/make`: a write asks the parts that apply first. What nothing names is left out, as `as` does.
- `http`: an answer in the format plang keeps a goal in is refused, signed for or not. A refused answer's plang body is not in the message.

**A kept value is still one (stage 5: 122, 123, 142, 143, 146)**
- In plang's store and a snapshot a type is written with where its schema stands: `{"name": "dict", "schema": "/createUser.schema.json#/properties/address"}`. Two places when it goes by another's name, and its fields when no file says it.
- Read back it is an address (`schema.IsAddress`). The file is opened by the first who asks for more than its name, through the types (`file.At`), and only when it was read before or may be read without asking.
- A field of one value stands where the written type's field stands, whichever parts applied (`schema.Stand`).
- What only an option says of an object that the file says too is not known after a read: it stops, naming the field.

**Two findings (145)**
- A write takes another part's answer only when it has all that the parts that apply keep.
- Json nobody has read goes as its characters when it is nested more than 32 deep, wherever it stands.

**The end of stage 5 (148 to 167)**
- `type/schema`: a type per kind of schema (156): `written`, `value`, `value/field`, `address`, `address/value`, `address/value/entry`. Which one it is, is decided at birth.
- A list or a dict of one type says it once, not each row (`schema.list.Row(type, view)`, `make.Entry`, `make.Bare`).
- `item/list/this.Generic.cs`: a typed list makes each row as the type it says its rows are (163), and that type is the app's own for the class, a choice's with its set (166).
- `module/variable/set.cs`: `as` answers an error for a FormatException or a JsonException, whatever the type is checked by. Any other exception is plang's own error (165).
- `type/this.cs`: a type's kind is made by the first who asks for it (167). A text made from a C# string went from 5,584 bytes to 280, a payment row restored from 17,046 to 10,885 (with a path's name made as its app's text).
- Not mended, in the backlog: a list with a wrong row is saved with the error in it; `as choice` fails; `Lower` makes no guid or datetime; the type list's class door names `choice<visibility>` as one word; `path.Resolve` is asked for every kept row.

**Stages 6 and 7, and a schema that asks about itself (168 to 187)**
- An llm step's `Schema` is a type or free words. A type is told to the model (`schema/serializer/Writer.cs`) and the answer is made it (`make.Create`); one that doesn't fit is asked for again, once by default (`Limit.retry`, 172).
- An answer whose schema may hold a secret is a `sensitive`: its characters are kept whole and shown as the value that was made, its secrets as `****` (`OpenAi.Raw`). `schema.list.IsSecret(type)` answers whether one may.
- An event on a type runs for the birth of everything that is that type (175).
- `schema/whole/this.cs`: one schema for each set (`Known`: the type alone, those that say more beside it, those that ask inside it), so a schema whose `if` asks about itself ends. Only a schema made in the same read, or for the same value, is written in: a file's types are finished when the read ends.
- What an `if` inside an `if` turns on is kept in the value (185).
- A problem on a secret never lists what is allowed, equal secrets are the same to `uniqueItems`, `enum` and `const`, and json's text nested too deep says so.
- To be measured by the codeanalyzer: `whole.Asking` gathers its types for each field asked inside (187).

**The build knows what a schema says (stage 8: 189 to 210)**
- The build's walk holds a variable by its type: a `set … as` a schema, a loop's item by what its list is of, an llm step's answer by its schema. `Hop.Of(type)` answers the type one step of a variable leads to: null is "it isn't there", and the step is refused in the run's own words (`variable.Unknown`); `item` is "not sure", and the build goes on.
- The generated `IClass.Check` asks it of each variable the step reads (`action.Variable`, what `Missing` asks at run); `variable.set` asks it of the one it writes. An action held as a value isn't asked: it runs later.
- `IScope.Scope()` answers the step's error, so a schema's file that is missing or broken stops the build. The surface golden is re-pinned for that line (193). The walk stands in the action's own frame, so a file is found from its goal's folder.
- What the model is told of a variable: a set takes only its own step's answer (202), a literal is the type the step declares, and a variable set as a type no longer has the type it was set from.
- A step that keeps its code is asked again when a step above it changed a type. A row typed by a schema's file is refused: rebuild the goal.
- `%!data%` is the last data returned to the goal: an action composed in C# leaves it as it was (`action.Leave`, 203).
- Not here: an event's goal and a recovery before a retry still replace `%!data%` (199, a small branch), an event may turn a refused permission into a yes (204, its own branch), `write out %form!type.schema%` is an error (backlog, 210).

**What the build may be sure of (211 to 221)**
- A variable set as a type is known by its type alone, a typed null (211). An empty value in its place would be judged: an empty text can't be a number, and the real one may be "12". So are a loop's item and an action's text (217); any other answer keeps its empty value, which by the measure refuses nothing a real one is taken for.
- When an option (`anyOf`) may say more of a field, the build isn't sure (212: `schema.IsOpen`). What each row of a list is has one answer, `type.list.schema.Each(type)` (214).
- `variable.Known(scratch, isWrite)` is the one answer to what a variable leads to: a type, why there is no such thing, or not there when it isn't known (216). The generated `Check` takes its error; the loop and `variable.set` take its type. A text in brackets on a dict is the same field as `.a`; on a list it is a row.
- What the build can't follow isn't known, and is no error (220).
- A step's known code is written by its actions, each asked `Know` over the pick's line (213).
- Cover judges a text with variables in it by what stands between them (219).

**Depth**
- The reader counts the schemas that stand in each other, across files, and refuses past `field.Deepest`. A named one keeps how deep it is, so the order a file writes them in doesn't matter (218). Fields aren't counted: they are read one after another.
- A value and its schema deep together: `make.Fit` asks whether the stack is long enough, and refuses the value when it isn't (221).

**Run before a push that touches what the build refuses:** `./dev.sh test BuiltGoalWalkTests`.

**Next:** the reviews of 216, 218, 219 and 221. After this branch: the permission gate (204), and a small branch for `%!data%` in events and before a retry (199, 203, 213).