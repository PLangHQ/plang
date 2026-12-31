# encryption 2a's fixes

**Verdict: FAIL** on one thing, finding 1. The other fixes hold.

## Findings

### 1. A value with no encryption pays: every variable in a literal is copied (blocking)
`type/item/dict/this.cs:441`, `type/item/list/this.cs:681`: `if (entry.IsVariable) entry = await entry.Settle();` makes a copy of the named Data for each one.

| Bytes per `set %r% = <literal>` | before (fdb6206bb) | now | `Follow`, no copy |
|---|---|---|---|
| dict, 2 variables | 18,177 | 19,017 | 16,897 |
| dict, 8 variables | 36,345 | 39,561 | 31,145 |
| list, 2 variables | 17,776 | 18,632 | 16,512 |
| list, 8 variables | 32,768 | 36,000 | 27,520 |
| dict, none | 10,456 | 10,456 | |

About 420 B for each variable. It also leaves a file unnarrowed: after `set %r% = [%f%]`, `%f%` was a dict before and is a `file` now (not read twice: the content keeps what it decoded).

**Fix:** `await entry.Follow(data.Context)` in place of `Settle()`, in both. Tried and reverted: cheaper than before the fix, `%nope%` and `%x.nope%` still fail `VariableNotFound`, the file narrows again, and the whole C# sweep has one red, the standing root one (`ATeachingFileThatCantBeRead…`). The five lines that keep the mark are also written twice, in `dict` and `list`.

### 2. One concept, one birth: an identity record is born three times (not blocking)
`module/identity/type/identity.cs:224-231`: a probe identity to see if one can be made, an empty one for its error, then the read. About 120 B for each identity record read (from 3,072 → 2,880 B, of which the skipped `Opened` saves about 312). **A signature that arrives doesn't pass here**: its signer is a text and goes through `Identity.Create` (`data/schema/signature.cs`). `Read` is called by `identity/serializer/Reader.cs:24` alone, for a record that is an object. One birth: one question on the record ("its `publicKey`, a text that isn't empty") that `Create` and `Read` both ask.

### 3. Names (not blocking)
`crypto/type/encryption/this.cs`: `public new string Key` hides `item.Key(context)`. My suggestion, and a poor one; `Id` with its comment was better.

## Holds
- **Signing:** an arrived layer signed by the app and saved is a `data` and reads closed, also when nobody had read it first, through a second variable, inside a literal, and signed twice. `%got%` keeps its sender's signature.
- **Plain read:** Store 12,944 → 13,072 B, Out 13,288 → 13,416 (parent of 2a → now; 2a was 13,328 / 13,672). The 128 B left came with the branch, the field on `data` I infer. Writes are as in 2a.
- `publicKey: 5` is refused at both doors; `Lock.Letters`; 3931962a9 and b0586a3a2 read, and their tests are green.
- encrypting 134, encryption 83, identity 127, signing 208, all green on b3d5c21f1 with nothing changed. The production code there is that of def8d9d90.

## The root request's 14 KB: there is none
It was one run. Three of each, load high:

| | runs, KB |
|---|---|
| parent of 2a (c7b68f615) | 3,147 · 3,152 · 3,153 |
| head (def8d9d90) | 3,150 · 3,150 · 3,158 |

Single runs at the steps between gave 3,168, 3,182, 3,158, 3,156, which don't add up either: under this load one run moves by more than the record's ±3 KB. I should have repeated it before reporting it.
