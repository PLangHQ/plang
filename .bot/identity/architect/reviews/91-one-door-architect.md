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

## The build: 5495bbd35 + 35d52b7ef, my read before the codeanalyzer's

Holds 102: `data.Open()` is gone, and its calls ask `Value()`. `View.Out` and `text.Encode` settle, take what the Data holds (`Peek`), open it (`item.Open`, the content door), and have it write itself; neither asks `Value()`. `source.Value` parses a resting kind through its kind, the source on the parsed value's history.

Notes:
1. `source.Open` holds its read per context and hands it only to its own writes (`Held`, private protected, for wire's pastes). That's content's shape (`content/this.cs:135-149`, the write forking on whether it was opened). The fork is not new to the branch.
2. `EnumerateItems` keeps `walked._item is source` (`data/this.cs:~542`), a type check in data (pattern 12). The honest reading is "not yet read", but the question belongs to the value. Its fix would need the item to answer an enumeration that reads and lets the Data keep the result, which `item.EnumerateItems(context)` can't (sync, no Data). Left as is unless the codeanalyzer sees a door.
3. Older, not 91's: json's parse is held per context (`kind/json/source.cs:21,28-30`), so two Data sharing one unread json in one context (`set %y% = %x%`, before either is used) get the same parsed dict once used. After `set %x.db% = "abc"`, `%y.db%` reads "abc" (consistent with June's reference rule), but `write %y%` still writes the old raw, since `%y%` holds the unread source. It was the same before 91 (the writers asked `Value()`, which answered the unread source). For the codeanalyzer to confirm; backlog, with the set copy-or-share question.

## Compared with the codeanalyzer's v13 (37a9923bd)

FAIL, sent to the coder: (2) EnumerateItems asks the value's own `IsFinal`, not `is source`. The codeanalyzer found the door my note 2 missed; also `HasRaw`/`RawUntouched` (boy scout). (3) Pin the literal rule: the two additions are deletable with nothing red. (4) A line on why `_read` exists. Agreed with mine: no writer asks `Value()`; `_read` is one answer per context, handed only to its own writes; signed json stays byte-identical (pinned by mutation); the re-pins keep their claims. My note 3 (the older shared-parse write) wasn't in its scope; it stays with the copy-or-share backlog item.

## v14 (d07de5ce1), cbbd85382

PASS. The fixes are pinned, and the once-only hand-off is pinned by mutation. Two open points:
- IsFinal is wider than "not yet read": false for dict and list too, since they render. EnumerateItems now renders a template container one level before the first iteration, where before it rendered each element as reached (pattern 11: lazier before). A plain list costs nothing (`Value() => this`). That one goes to Ingi.
- set's `unread` changed 2 of its 3 sites for non-source values: a strict image's sniff on content is gone, and store-as-is fires for a strict dict/list of the same type. Sent to the coder to pin on HEAD first; if red, the narrower question is a locked member, so Ingi's.
- "Handed once": a parallel write of one source in one context, or an Open with no write after it, can still hand the wrong thing. The root is that the hold belongs to the write, not the context: View.Out handing the opened value to Output. Item.Open's signature is locked. Backlog, only if parallel writes of one source turn out to be real.
