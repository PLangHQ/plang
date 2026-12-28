# kept-values — codeanalyzer v2

**Verdict: PASS (CLEAN, one stale comment)**
**Next bot: tester**

Judged: `a69551c9b` against `228955cf0`.

## v1's findings, by pattern
| v1 | Pattern | Now |
|---|---|---|
| 1 a dump read files | one question, one answer | fixed: `View.debug` overrides `Content`. Override removed: KeptFileTests 6 red |
| 2 `Record` named `setting` | a choice belongs on the element | fixed: `setting/serializer/Reader.cs`; `Record` has one rule |
| 3 the waiting question | one door | fixed in `Decode` and `Open`, one `Refusal`. Old `Open` line back: GateContentWaitsTests 2 red. The dropped question is in the backlog |
| 4, 5 comments, ternary | — | fixed |
| 6 two phrasings | — | one wording; the sentence stands in `View.Make` and `Record`. Accepted: sharing it takes a new member |

## One thing left (coder, next commit; no new round)
- `PLang/app/type/item/setting/this.cs:78-80` still says a bare setting's decline is one "that the record reader
  answers with the null value". `Record` no longer does that: `setting/serializer/Reader.cs` skips a bare object before
  `Create` is reached, and a `null` from `Create` now makes `Record` throw `CreateItemDeclined`. The branch made it false.

## The new `reader.Source` condition (`bool`, `number` readers)
- Run: a bad value alone, in a typed list, in a kinded number, as a dict's entry and as a list's row, all in plang's
  form, is still refused. Dict entry and list row give the same with the condition taken out.
- Refusing unconditionally: StartTests 2 red (`--test.enabled=5`, `=abc`), MadeOfNothingTests 1 red.
- By reading: `Source` is also null for a plain json read (`IReader.cs:51-55`), so those leave a bad value empty too,
  as before the branch. The readers' comments speak of held values only.
- The member-write question (`--test.enabled=abc` runs as a plain run) is in the backlog.

## Outside the branch (one line for the architect's backlog)
- `type/item/note/this.cs:70` reads `Content` on `!Success` alone, so a read that waits gives notes with no lines (by
  reading; notes are under `/system`, where I'd expect no question).

## Locked core: added members since 228955cf0
| Member | Where | Ingi's yes |
|---|---|---|
| `private protected virtual Content` | `app/View.cs` | none |
| its overrides in `debug` (new in v2), `snapshot`, `sent` | `app/View.cs` | — |
| `internal sealed class setting.serializer.Reader` (implements `ITypeReader`; nothing calls it by name) | `type/item/setting/serializer` | none |
| `private content.Refusal`, `content.IsData` | | not needed |

Nothing public or protected was added; SurfaceTests is green. Whether the internal reader counts as an addition to "the
serializer" is the architect's call.

## Shape smells (1b), v2's lines
| Smell | Answer |
|---|---|
| glued name, verb+noun, naked collection, middleman, cross-file lock, stored twice, split lifecycle, flat copy, raw hand-off, stray helper | no |
| creative name | minor, older: `k` for the number kind in `number/serializer/Reader.cs:22`, beside `kind` |
| broken seal, opened box, clr leak, late stamp, envelope | no new one |
| fork | v1's is gone. `Source is null` is a condition on the read, not on a type; accepted |
| eager placement | no |
| second answer | as v1 (`IsData`); tracked in v1's report |

## Run
- KeptFileTests 100, MadeOfNothingTests 30, GateContentWaitsTests 3, PlangAddressTests 5, SentIdentityTests 2,
  SurfaceTests 3, StartTests 61 + 11: 0 failed. The wider suites are the coder's counts.
- Mutations reverted, probe deleted.
- Bench (birth, request; load 2.49): sub birth 39 KB, root birth 2176 KB, sub request 206 KB, root request 3588 KB,
  held flat. Against `last-answer` tip (39, 2183, 206, 3610): nothing grew. v1's 41 KB sub birth did not repeat.
