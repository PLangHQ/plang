# as-decimal — codeanalyzer v2: PASS

What changed since 10f4bb937, at b183cc442.

| v1 finding | now |
|---|---|
| 1. a typed list kept its old rows | fixed, tested; list of lists gives the inner kind too |
| 2. two decimals of one written number | fixed, tested; only a binary float looks for the written characters |
| 3. `hash` kept its algorithm | refused, for a hash and for a text of one; `path` stays (decision 16) |

- **The `!Names` guard is out.** I tried what it might have stopped (text, number and duration taken to another kind and
  back, by variables, templates and a read file): each comes back as asked.
- **A comma is in no number** (decision 17): refused as int, long, uint, int128, biginteger, half, kindless `number`,
  and in a list of decimal.
- **`Joined`** is the one answer for the mix; no locked surface gets a member (`hash.Takes` is the module's own type).
- **Allocations** (Release, TieredPGO=0): list reads and four arithmetic steps are v1's numbers; `add int` 16,000
  (was 16,056).
- **The 112 B** was a two-step goal, `set %a% = "7" as number int` then `set %b% = %a%`: it is now 14,944 B against the
  parent's 14,888 (+56), and the decimal one is the parent's. Not blocking.
- `AsKindTests` 40, `DecimalWinsTests` 29, `TypedListAsTests` 60, all green. The full run is the coder's, still to come.

## One small thing, not blocking
`module/crypto/type/hash/this.cs:141`: a digest naming no algorithm, asked for an unknown kind, says
`a  hash can't be made a md5 hash`. It should say md5 is no kind of hash, as the prefix case does (line 103).
