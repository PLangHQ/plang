# sensitive 31, 33 (+ the eight findings), 1b: NEEDS WORK

Commits e9e40f1b8, 73ed2689c, d9a78f257, 821a4d635, read at d3987ee72. The 1b places do what decisions 34, 35, 36
and 42 say. What is left: one index hop with no test, one test decision 40 asks for, and one door (`separator`) that
still answers on `****`.

## Run by me
- C# sweep: Modules 42 red of 2538; Wire, Types, Data, Generator, Runtime green.
- The 42: 41 are `SensitiveSentTests` (request, refused request, what is kept, file, llm message, saved answers,
  programs), 1 is `ATeachingFileThatCantBeRead…`. Each of the 41 fails because stage 2 isn't built (`****` sent, not
  stopped, `Cannot bind a sensitive to text`, `%onstream% holds a null`); none with a 1b error.
- `plang --test` after `dev.sh build`: 345 pass, 1 skipped.
- Bench: birth 55 KB / 2205 KB, request 244 KB / 4080 KB, held 2.2 MB. Against the row on 97a98453b (53 / 2198,
  242 / 4079) every byte number is inside its band. Times were taken at load 27 and say nothing. Row added to
  `Tools/Bench/record.md`. (Its `plang --test` column first showed 4 fails: I skipped `build`, so it ran a stale
  binary.)

## The 1b rows, run again (made-up secrets)

| place | now |
|---|---|
| `list.join` | `ElementNotJoined` |
| group by a field holding one | `SecretAsked` |
| index, read / slot / set | `SecretAsked` (a secret), `SecretInside: p is a secret` (a holder) |
| contracts, sign and verify | `SecretAsked` |
| base64, named and holder | stops where used |
| `contains`, `startswith`, `endswith` | `SecretAsked` |
| hash of a holder | `SecretInside: form.p`; a named secret hashes its characters |
| sign, named / dict / list | `SecretInside` |
| template filters, loops | stop; a shown secret answers a secret; `{% if password == '****' %}` is no |

## The two index rows
A secret index is stopped in **two places**, by kind of key: `sensitive.Letters` (the key is the secret) and
`dict.Letters` / `list.Letters` (the key holds one). `Index.cs` asks it at three hops (48, 57, 66).

With all three hops back to `ToString()`, the two rows stay green because neither place is what fails them:
- `set %users[%password%].name% = 1`: `users["****"]` is a text, so `CannotSetChild: a text can't hold an added
  member`. (That message also names `%****%`.)
- `set %x% = %users[%form%]%`: there is no such key, so `VariableNotFound`.

## Mutations (reverted; worktree removed)

| change | red |
|---|---|
| `writer.cs:83` without `IsToken` | `StoredPropertyTests`, the two `PropertiesWireShapeTests` |
| `View.Check` not called on a pasted slice | `AReceivedDict_WithAHiddenSecret_Stops` |
| base64 `View.Use` → Out; template `json`, `text` filters → Out | yes |
| `Asserts`, group, `startswith`, `text.Contains` back to `ToString()` | yes |
| `dict.Letters`, `list.Letters` without the write | yes (join, group, contracts, index) |
| cache `CacheKeyUnread`, assert's cause, `Answer`'s characters | yes |
| **`Index.cs:57` (slot) → `ToString()`** | **nothing** |
| **`dict.Contains` → `ToString()`** | **nothing** |

**PropertiesWireShapeTests:** the datetime and bytes tests now assert the type that comes back, and both go red
without `IsToken`. The third change is its comment only. All three are right.

## Findings

### Pattern 8 (deciding by a value's contents)

**1. Medium: the index's middle hop has no test.** `type/item/variable/code/Index.cs:57`. Its one row
(`SensitiveLettersTests.cs:77`) can't tell: put a dict under `"****"` and the write goes through without the letters
(run). Give that row a dict there, and have `Stopped` / `AnIndex_…` assert the error's key (`SecretAsked` or
`SecretInside`), so no row passes on an unrelated failure.

**2. Medium: a secret as a separator is taken as `****`.** `type/item/separator/this.cs:51` makes its text from
`raw.ToString()`, so `list.join(…, Separator=%password%)` succeeds and answers `a****b` (run). A `text` slot refuses
a sensitive; this one, a kind of text, does not. Decision 34: a use gets the characters or stops. The file is from
before the branch; the join is the branch's.

**3. Low: three more places still read `ToString()`.**
- a field name: `list.query` `{group: %password%}` groups by `****` and answers one group keyed `null` (run). The
  same `field.ToString()` is at `type/item/list/this.cs:772, 963` and `type/item/dict/this.cs:445` (read).
- `type/item/directory/this.cs:81`: `contains` asks the folder for a name holding `****` (read; older).
- `dict.Contains` asks the letters but nothing pins it (mutation above).

### Pattern 12 (a question several members answer)

**4. Low: "does this token say its type?" is still asked twice.** `View.cs:253` also asks `type.kind.IsEmpty`;
`wire/kind/plang/writer.cs:83` does not. So a number property loses its kind: a decimal or a float reads back as
`double`, an int as `long` (run). Older than the branch, in a line 31 touched; decision 31 says the rule is asked
in one place.

### Tests and messages

**5. Medium: decision 40's test is not there.** "A test pins the step: hashing `%t%` stops." I found none in
`PLang.Tests` or `test/plan/sensitive` for `set %t% = %form%, type=text`.

**6. Low: only hash and sign name the variable.** Join, group, index, contracts and a template say
`p is a secret`; hash says `form.p`. `InsideException`'s own summary promises the path. `.Of(name)` is called in
two places.

## Checked and fine
- 31: a secret, datetime and bytes property keep their row and come back as what they were.
- 33: a template's answer holds the characters in place; one inside a structure is a hidden one.
- The eight findings from v1–v3 I raised are in, with tests (join, the assert's cause, the cache key, the
  asked-answer check, names, a key set as a number).
- Surface: `View.Use` and `Letters` are decision 19 (Ingi).
- `stream.Content` lost its `CanRead` guard; `Read` already guards it.
