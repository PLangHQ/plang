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

## After the coder's probe (before the codeanalyzer's view)

The probe confirms the trace: 6 reds, one cause, the verbatim face lost (a text channel's write, a saved copy's hash, a rendered json's characters, a url's resting `{item, json}`, an encode's failure moving earlier). So `Value()` can't parse json.

The coder's shape: `Value()` answers the json item as now, and the json item (`kind/json/source.cs`, which already answers `Order` and `AsBooleanAsync` itself) parses once inside itself at its first structural question, keeping its raw for `Output`. `Open()` and data's `is source` branches go. That is pattern 8 (the value answers) and 11 (the first asker loads it). It is better than today in one more way: `%cfg%` navigated once still writes verbatim, where today the Data narrows to the dict and writes it re-encoded.

My risks for it:
1. **The held parse must give one answer and never be written.** A json item in a program's slot is read by every run (`source.cs:160-162`). Its parse is a cache that gives every run the same answer (allowed), but only if no run's write lands on it. A member set must write on a copy and rebind (`this.Navigation.cs:31-`). A child taken through `%cfg.db%` and set later must not reach the cached dict. Otherwise it leaks across runs, and the raw goes out stale.
2. **The typed ask.** `Value<T>` (`data/this.cs:613-617`) opens a source before `T.Create`. Without it, a `Data<dict>` holding json needs the json item to answer the make, not an `is source` in dict's Create.
3. **Tests that pin the narrow** (a Data that is a dict after navigation) go red by design. Each needs reading: is it a pin of the narrow, or of what was navigated.

## Comparison with the codeanalyzer's view

It agrees on my risks 1 and 2 and makes them concrete, checked in the code (`source.Clone() => this`, `source.cs:123`; the json item's parse is held per context, `kind/json/source.cs:21,28-30`):
- `%cfg.db%` hands out a child of the held parse (`source.cs:346`). A later `set %cfg.db.x% = 1` changes that inner dict in place, and no rebind reaches the root (`this.Navigation.cs:52,68`). The json then goes out as its old raw while a re-read shows the change. Module actions that change a value in place (`list.add`) never pass through `Navigation.Set` at all.
- The typed ask can't make a dict from the json item through the members that exist (`dict.Create` → `source.Clr`, no context). It would need a new item virtual, an addition to the locked surface.

So the coder's item-held parse is out.

Its two alternatives:
- **A written mark.** `Value()` parses and narrows, and the dict writes its source's raw until a mutator marks it written. My objection: the same nested hole. A change inside `%cfg.db%` marks the inner dict, not the root, so the root would write stale raw unless every write walks its children. That's state on every container, and a missed mutator is a silent stale write.
- **The third.** Data stays the one holder and narrows as today, but the parse becomes a private step of data's own uses (navigation, set, foreach, compare, typed ask), not a door. The four outside callers ask those members instead; `source.Get`/`Fact` stop calling back into their Data. No new surface, no new state, nothing to diverge. Verbatim holds until the first structural use, as today.

Mine: the third. The one thing for Ingi is that the parse step still exists, privately, inside data.
