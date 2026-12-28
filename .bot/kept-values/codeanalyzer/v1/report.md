# kept-values — codeanalyzer v1

**Verdict: FAIL (NEEDS WORK)**
**Next bot: coder**

Judged: `ac79da017` against `228955cf0`.

## Run
- KeptFileTests 94, MadeOfNothingTests 23, PlangAddressTests 5, SentIdentityTests 2, SurfaceTests 3: 0 failed.
- The neighbouring suites are the coder's counts; not run again.
- By mistake I started the full `./dev.sh test` (through `heavy`) and stopped it within seconds. No result from it.

## Findings, caused by the branch (fix here)

### 1. A dump reads the file, and fails when it is gone — run
`PLang/app/View.cs:305-307`, `:319`. `Content` applies to every view that writes with the plang writer, and only
`snapshot` opts out. So `View.Debug` now reads files and fetches urls, and a dump of a read-never-opened file that was
removed answers `NotFound` with nothing written (probe: `Plang.Encode(…, View.Debug)`). Before, it wrote the path.
A dump should show what is held and do no I/O.
Fix: `debug` overrides `Content` as `snapshot` does (`new(data)`). Test: the dump of a gone file names its path.

### 2. A type named by class in the fallback reader — by reading
`PLang/app/type/reader/Record.cs:64` — `owner.ClrType == typeof(global::app.type.item.setting.@this)`.
Patterns: a choice belongs on the element (tell 4, *fork*). The general reader learns one type by name to keep its
empty answer. `setting` should answer it: a reader of its own in `type/item/setting/serializer` that gives the null
value for a bare node, so `Record` has one rule (value, or decline). No new core member.

## Smaller (same files)
3. `content/this.cs:141-142`: a waiting question (`sample.Exits`) is replaced by a new `PermissionDenied`, so the
   question is lost; CLAUDE.md says it is handed back whole. No test: deleting both lines leaves the four new classes
   as they were except for the two `.plang` cases that the `IsData` mutation breaks (run with it). The old code threw a
   null reference here, so it is better than before. Either test it or say in the backlog that the question is dropped.
4. `bool/serializer/Reader.cs`, `number/serializer/Reader.cs` summaries narrate history ("the reader it supersedes",
   "the 15-arm switch dissolved"). Older comments, boy scout.
5. `number/serializer/Reader.cs:28`: `text = reader.String()` assigned inside a ternary's argument. Read the token
   first.
6. `Record.cs:69` `Nothing` and `View.cs:417-418` say one thing in two phrasings under one key. One is enough if it
   can be had without a new member.

## Locked core: added members
| Member | Where | Ingi's yes |
|---|---|---|
| `private protected virtual Content(data, reference, context)` | `app/View.cs:319` | none |
| its override in `snapshot` | `app/View.cs:494` | — |
| its override in `sent` | `app/View.cs:815` | — |
| `IAddressed.Expect()` (module's interface, not core) | `module/http/IAddressed.cs:35` | not needed |
| `content.IsData`, `Record.Nothing` (private) | | not needed |

`View` is the write's chooser; whether it is in "the serializer" is for the architect. Nothing public or protected was
added and SurfaceTests is green.

## Behaviour that changed, for the architect (as planned, worth knowing)
- Saving, sending, hashing or keeping an unread `url` now does an HTTP GET; an unread `file` is read. `hash %file%`
  therefore hashes the content, so a hash stored before from an unread file no longer matches (by reading).
- A file that is gone stops the write, where its path was written before (tested).

## Shape smells (1b)
| Smell | Answer |
|---|---|
| glued name, creative name, verb+noun | no in added members |
| naked collection, middleman, cross-file lock, stored twice, split lifecycle, flat copy, raw hand-off, stray helper | no |
| broken seal | `View.cs:306` `data.Peek() is content` — the view must pick before the record's type is written; a member on `item` would need Ingi. Accepted |
| opened box, clr leak, late stamp, envelope | no |
| fork | yes: finding 2 |
| eager placement | no |
| second answer | yes, older plus one: "is this plang's format" is asked by `channel/format/this.cs:22`, `http/code/Default.cs:474`, `content.IsData` (new), `View.cs:305` (new). One member on the kind is a locked-core addition: backlog |

## Checked and fine
- Property rows, list rows and dict entries holding an unread file are written as content (run).
- A secret in a `.plang` file stops a save and shows `****` on `write out` (run).
- A loaded `.plang` file written as json or text gives the value, not the signed document (run).
- A written-out file kept in a snapshot comes back (run).
- Bad `bool`/`number` text, alone, with a kind, and as a typed list's row, answers an error on the binding, no throw (run).
- A `file` value from outside sent on after `%x!path%` ships this app's file: the same with the new write off, so not
  the branch's (mutation, run). `from-outside` owns it.

## Deletion test
`View.Write`'s substitution off: 76 of 94 KeptFileTests red. `IsData` branches off: 2 red. `Exits` refusal off: none.

## Bench
Row added to `Tools/Bench/record.md` (birth, request; load 2.05). Against `last-answer` tip: sub birth 41 KB vs 39,
root birth 2177 vs 2183, sub request 206 vs 206, root request 3597 vs 3610, held flat. The diff adds nothing made at
birth, so I put the 2 KB down to what came before this branch; not measured A/B.
