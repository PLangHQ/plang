# codeanalyzer v8: plang.js stage 2a, after the auditor — FAIL, next: coder

Judged `cb018a5b8`. Scope: `1168f010e..cb018a5b8`, `js/plang` and its tests.

**A1 to A5 hold.** Two findings, both small, both added by this round, neither a security hole.

Patterns: one question, one answer, on the element (12); "No runtime code for tests" (branch rule).

## Findings

### 1. second answer — "is this address this site's?" is answered twice, and the two differ
- `js/plang/app/screen/element/this.ts:112` (`isPlangs`): `origin === location.origin`
- `js/plang/app/channel/type/message/this.ts:89` (new, A3): `protocol !== location.protocol || origin !== location.origin`

A `blob:` address has this site's origin. So a link to one is taken by plang (`preventDefault`) and then refused by
the second rule. Probed in Chromium: `<a href=URL.createObjectURL(new Blob(['a report']))>`, clicked →
`defaultPrevented` true, shown on the page: `blob:// is not this site: only its own goals are called`. A file the
page's own code made (an export, a receipt) can't be opened by a link, unless it says `download`. Before this round it
failed too (`NotPlang`): plang.js took the link then as well.

**Fix:** one member on the goal (`goal/this.ts`, e.g. `isThisSite`: protocol and origin), asked by both `isPlangs` and
`Message.#send`. A `blob:` link then stays the browser's; `call()` of `data:`, `blob:` and another site is still refused
before signing (the three rows of `AnAddressThatIsNotThisSites_…` stay). Add a test: a `blob:` link is not prevented.

### 2. A member only a test reads — `Signature.under`
`js/plang/app/type/item/signature/this.ts:36-38` (the field, its doc), `:66`, `:124-125`. No production script reads
`under`: the layer under is written from the record's kept characters. The one reader is
`PLang.Tests/Wire/js/plang/ReadTests.cs:192`.

Deletion test: with `under` taken out, `ReadTests` 30 of 31 pass, the one failure that assertion; `WriteTests`,
`SigningTests`, `SendTests`, `ShowTests`, `GoalTests`, `FailureTests`, `KeyTests`, `RefusalTests`, `BuildTests` all
green. Reverted.

**Fix:** remove the constructor parameter and its two arguments. The test keeps `text|hello` and the written-as-it-came
check.

## Nit, not counted
- `screen/element/this.ts:41` `around` is the DOM's `closest` under a new name. `closest` keeps the word it has.

## Smells, over the files touched
| Smell | |
|---|---|
| second answer | **yes**, finding 1 |
| fork, verb+noun, glued name, naked collection, middleman, cross-file lock, stored twice, split lifecycle, flat copy, raw hand-off, stray helper, broken seal, opened box, clr leak, late stamp, envelope, eager placement | no |
| creative name | the nit |

No C# production file changed by this round, no locked-core surface. Every guard with a body returns early.

## Checked, no finding
- A1, A2: no script outside `Element` reads a member off a node a form's input name can hide. `Form` reads `elements`
  off the prototype; `FormData` takes the form itself.
- The signed bytes: `#signed` matches `ToSigningBytes` under .NET's default encoder (short escapes, `\u0022`, upper-case
  hex, non-ASCII and DEL, a literal backslash-u left alone).
- The signature reader: a second value refused, as `data/schema/signature.cs` does; `contract` on the wire, in the
  signed bytes and in the tests' stand-in.
- A5: a call with no property has no input, so a GET.

## For the architect, a note
The coder's limit "`document` has the trait of A1 for `<form name="body">` and `<img name="title">`" is wider than
those two: a `<form>` or `<img>` named as any `document` member hides it (`querySelectorAll`, `createElement`,
`createDocumentFragment`, all of which plang.js calls). That is the site's own markup, not an input's name. Read, not
probed.

## Bench
planghost (i5-11300H), `BENCH_SKIP="build birth request"`, load 2.93, row in `Tools/Bench/record.md`.

| | `2733dd3d0` (v7's rows) | `cb018a5b8` |
|---|---|---|
| sweep | 102.6 to 132.5 s | 130.0 s (red: Modules, as before) |
| `plang --test` | 4.4 to 4.5 s, 553 pass | **7.2 s**, 587 pass |

`plang --test` is outside its earlier range. It comes with the merge of runtime2, not with this branch's code: the branch's
own C# against runtime2 is three browser lines and two number readers, and the merge brought signing and encryption tests.
Run alone, those folders (`module/signing`, `plan/encryption`, `module/crypto`, `module/key`, `module/file/save`, 51
tests) take 5.4 s of wall time, the whole suite 7.6 s. Not measured: runtime2 itself on this machine. Not a finding.
