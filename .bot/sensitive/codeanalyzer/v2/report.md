# sensitive 1a + 1d (decisions 2, 3, 10, 15, 16, 25, 26, 27): FAIL

Reviewed at 1da7ae01b (1d merged at 8974618c8). Every touched production file read whole. The rulings that landed
after the High (33 to 36, 42724a1a9) are noted beside their findings; nothing below was re-run on them.

## Findings

### 1. High: `list.join` of a secret is plain `****` text (decision 34, in 1b)
`PLang/app/type/item/list/this.cs:740` joins `element.Value()?.ToString()`, which is what a secret shows, into an
ordinary text. Run: join `["salt-", %alice%]`, hash it; join `["salt-", %bob%]`, `crypto.verify` against the first
hash answers **true**. A join of built texts gives `Bearer ****,Bearer ****`, plain and hashable. The line is older
than the branch and the file is untouched; the branch's claim is what it breaks.
Line 913 (group) keys on the same `ToString()`. (Corrected: unique and sort go through `Compare`; lines 751, 837 and
942 read a field's name.)

### 2. High: a container holding a secret, converted `as text` (decision 33, in 1d)
`set %t% = %d%` as text, where `%d%` is `{"p": secret}`. Hash it, then verify with another secret: **true**. Run.
(Corrected: `%t%` stays a dict, `type=dict`, the set drops the asked type silently. The collision is the dict's hash,
which 1b stops; `as text` is no second route.)

Pattern of 1 and 2: only `text.Rendered` turns "a secret was written" into a secret; every other producer of text
from values drops it. Pattern 12 (one question, one answer, on the element).

### 3. Medium, by reading: `ui.render` (decision 35, in 1b)
`module/ui/code/Fluid.cs:388` writes through `text.Writer` and never asks `HasSecret`: the rendered page or prompt
is ordinary text holding `****`.

### 4. Medium: an assert's message that can't be written is replaced, silently
`module/assert/code/Default.cs:178,189`: `Said` answers null when the encode fails (an unset variable in the
message), and `otherwise` takes its place. The author loses the message and is never told why. `error.throw`'s
`Shown` (`module/error/throw.cs:103`) stops with the error for the same failure.
Fix: say the failure in the assert's error (its message, or a cause).

### 5. Low: nothing pins `sensitive.Rank` above 101
Mutation 900 → 101: no test failure attributable to it. `base64` 200, `binary` 250 and `hash` 260 would then drive
a comparison with a secret, and a hidden one would no longer stop. A test of a hidden secret against a hash pins it.

### 6. Nits
- `module/on/cache.cs:57`: a built secret as the Key stops (right), but says the key "is empty".
- Creative names: `Said`/`said` (`assert/code/Default.cs:178`), `said` (`error/throw.cs:60`, it is the message),
  `read` for an offset (`type/item/text/this.cs:153`), `asked` for a Data (`channel/type/stream/this.cs:147`).

## Older smells in touched files (boy scout)
- `type/item/text/this.cs`: `AreEqual` beside `Equals` (second answer, 46bb888d5e); `GrepCount` (verb+noun,
  41056f6f6f).
- `channel/type/stream/this.cs:224`: `ReadAllBytesAsync` (No `Async` in a name, 1dd447b738).

## The questions

**A value above `Rank` 900, or a compare without `Compare`?** Above: only null (1000) and an unread json source
(`int.MaxValue`), which opens and ranks again, so the secret drives. Without `Compare`: `list` join, group, unique
and sort use `ToString()` (finding 1). `sensitive` overrides no `Equals`, so CLR equality is by reference.

**`hash.IsMask`'s two digests per verify:** nothing next to the step. Agreed.

**Who should know what was written and where:** the writer. Decision 33 says so.

**`source.cs`'s new condition:** pinned (removing it fails the built-text and salted tests). No objection.

**`Said` and `Shown`, two private copies:** no existing owner does it without adding to a locked surface; the text
kind's `Encode` is the door and both use it. They differ only in what a failure does (finding 4).

**Can a built text show its characters?** Not through any path tried: error message, throw, formal, debug,
snapshot show the mask; `%password.Characters%` and `.Length` are `VariableNotFound`; a path from a secret fails
without the characters; a built secret as a cache key stops. The store keeps the characters, as decided.

**`ToString` answers what it shows:** right for display, and the source of finding 1 wherever it is used as the
value. The whole list is the next report (37).

**Speed:** a text with no secret makes the same `new text(shown, family)`; the added cost is two writer fields and
one `Take()` per variable. Bench at 97a98453b (load ~43, so bytes only): birth 53 KB and 2198 KB, request
242 KB and 4079 KB, held 2.2 MB, against base 53 / 2207 / 246 / 4080. In band.

## Mutations (all reverted)
| mutation | result |
|---|---|
| `IsMask` without the quoted form | `Verify_AgainstTheMasksOwnHash` red |
| `Rank` 900 → 101 | nothing attributable |
| `Pour` without the `IsHidden` check | hidden-secret hash tests red |
| `source.cs` condition removed | built-text and salted tests red |
| text writer notes a secret only at depth 0 | `ATextBuiltFromAValueHoldingOne` red |
| `throw.Shown` → `Clr` | throw tests red |
| `assert.Said` → `Peek` | `AFailedAssert_FillsItsMessage` red |
| stream `Ask` → `Value()` | `Ask_ShowsItsQuestion` red |

Not mutated: the goal channel's `Ask`, the output reader's question.

Sweep at 1da7ae01b: Modules 72 red of 2447, the rest green; the reds are later stages' tests.
