# 91: Value() the only door, my trace (before the coder's probe)

## What Open() does that Value() doesn't

`data.Open()` (`data/this.cs:387-403`) is `Value()` plus one thing: when the answer is a resting `source` (an unread json), it parses it through its kind (`source.Parse`, `source.cs:290-291`), puts the source on the parsed value's history, narrows the Data to the parsed value, and turns a bad parse into `MaterializeFailed` (`source.Unread`).

`Value()` leaves the json unread on purpose: `source.Value` answers `this` for a kind that rests (`source.cs:205-208`, "the courier keeps it unread").

## The 10 calls (6 files)

All are uses that need the parsed shape: the app.pr identity read (`app/this.cs:451`), `is` (`Operator.cs:182`), foreach (`data/this.cs:569`), a typed ask (`:615`, with its `is source` branch `:613-617`), compare (`:685`, both operands), a member set (`this.Navigation.cs:41`), a navigation and a `!` fact (`source.cs:344`, `:353`), and llm's json check (`OpenAi.cs:370`).

## Who depends on the rest

- **Verbatim passthrough** (`LazyDeserialize/IntegrationCutsTests/Cut1_VerbatimPassthrough.cs`): an untouched json Data writes its raw bytes into the wire's value slot. The writer reads `Peek()` (`View.cs:95`), and `Settle` returns a Data with no variables as it is (`data/this.cs:149`), so the wire never calls `Value()`. The probe should leave Cut1 green.
- **The narrow is what matters, not the parse.** If `Value()` parses and keeps the parsed value (the source is Cacheable when it holds no variable, `source.cs:136`), then any `Value()` on a relayed json loses the verbatim bytes for every write after it. A signed Data written from the parsed value instead of its raw bytes would be the case to watch. `Settle` doesn't touch a signed Data, but a `Value()` somewhere upstream would.
- **The typed ask is unchanged.** A `Data<text>` slot holding json already opens it (`:613-617`).
- **Other `is source` readers** (`View.cs:151`, `snapshot/this.Variables.cs:16`, `type/this.cs:392`, `format/item/reader.cs:92`, `llm/query.cs:66`) read a slot or `Peek()`, never a `Value()` answer. 91 doesn't touch them.

## The question the probe answers

Does any `Value()` caller hold a json that later goes out, and rely on it going out verbatim? If not, the shape is: `source.Value` parses a resting kind as `Open` does, and `Open()` and both `is source` branches go. If one does, that caller is a courier opening a value it only carries (broken seal); the fix is there, passing the Data whole, not a second door.
