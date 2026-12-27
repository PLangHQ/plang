# v31 — stage 7, the fix for 180, and the small shapes with 77 (50bfde3ac, 2eb8bb5dc, f704262c0)

Run at 316063c7a, beside 3ca3adad0 (before 180's fix). Probes with made-up secrets, no key in the environment.

## Verdict: PASS

The three commits do what 180 to 182 and 77 say. Nothing wrong was found by running. Two small shape points and one cost point, already ruled (191).

## Findings, by pattern

**One question, one answer on the element**
1. `schema/whole/this.cs` `Of`: a set of parts is found by the type **object**, so the same set is built again (716 builds for 249 sets on security's file). Ruled 191: mended in a small commit, not holding this verdict.

**A compound name is a dot path / name it what it is** (small)

2. `schema/whole/this.cs:71-78`: `Set(Known)` has a local function `Number(type)` that hides the method `Number(object)` it calls through `this.`. `Set` also answers a key, `_known` holds schemas, and `Known` is the record they are keyed by. A reader has to check each.

**The value answers** (small)

3. `schema/make/this.cs` `IsDeeper`: a second read of the same json text with its own `Utf8JsonReader`, to learn why `Json` answered nothing, and `text.ToString()` for the text's characters. The reader that refuses could say "too deep" itself.

## Tried

**Secrets in a failed rule (77).** 18 shapes. In 13 the old code printed the made-up secret (`const`, `enum`, on a field, the root, rows, under `allOf`, `then`, `$ref`, others' type, and where only `then` or `anyOf` makes it a secret). The tip prints none. Two secrets that are equal now count as equal in `uniqueItems` (the old code took the pair).
- A `pattern` still prints its own regex (`must match ^…$`), and a pattern is not one of the words `SecretInside` looks for. Only a file that writes a secret as its own regex is touched; 77 names `enum` and `const`. No change asked.

**Writes in a file's shared types (row 46, second pair of eyes).** A dump of every type, schema, rule list and field a file's type reaches, by object, before and after checks and later writes. On 3ca3adad0 the two self-asking shapes come out **changed**; on the tip they and nine more (`if`/`then`/`else`, `if` inside `if`, `anyOf`, `allOf`, rows, others' type, two files, an `anyOf` field, a recursive `if`) come out **the same**. None found.

**Cost (187).** Bytes for one check, value only (median), before → after. Load 18 to 40, so times are left out of the judgement.

| File | 3ca3adad0 | tip |
|---|---|---|
| ordinary, one `if` | 128 KB | 129 KB |
| 20 / 100 / 300 `if`-`then`s | 211 / 617 / 1,590 KB | 247 / 796 / 2,133 KB |
| 20 / 100 / 300 fields asked inside | 337 / 1,262 / 3,505 KB | 378 / 1,462 / 4,116 KB |
| one `if` of 300 parts in one field | 184 KB | 124 KB |
| 1,000 rows, ten `if`s | 124 MB | 134 MB |

Linear in the parts, up to about a third more where many `if`s stand side by side. An ordinary file costs what it did. 1,100 fields asked inside is refused ("combine in too many ways"), on both.

**Security's 55 KB an object** (sent to the architect): builds 74 / 179 / 431 / 716 at 40 / 121 / 364 / 1,093 objects, so not one per object; 249 distinct sets at 1,093, see finding 1. The rest is the `if`s' trial walks (70 an object, growing with depth). `Asking` is about 1.7 KB a call: 40% of the bytes at 40 objects, 15% at 1,093.

**v29's findings.** The teaching says `retry: 0` again; the file's three lists are filled through the file; `Kind()`, `types`, `places` named. `raw.ToString()` behaves as 181 says: a secret answers what it shows.

## Suites

- C#: `Modules` 24 red, 23 of them S8xx (stage 8, not built) and `ATeachingFileThatCantBeRead` (older), as the coder said. The other suites are green.
- `plang --test`: 393, 390 pass, 1 fail (`EachRowIsAnOrder`, as before), 1 stale, 1 skipped.
- Bench: `sweep` and `ptest` only (the diff is on no birth or request path), row `stage7`. Taken at load 33, so its times don't compare.

## Not tried

- The live model, and a secret through the llm step by my own probe: the suite's rows and security's reading of 50bfde3ac are what stand for it.
- No deletion tests this round.

## After 191 (e5b8d900d, counted at 625e6c1e2)

**The count, security's file:** 41 / 90 / 152 / 249 types built at 40 / 121 / 364 / 1,093 objects, so 249 for 249 sets. At 1,093 objects 515 MB → 303 MB by the same counters (the coder's probe: 616 → 379).

| One check, value only | before 180's fix | v31 | after 191 |
|---|---|---|---|
| ordinary, one `if` | 128 KB | 129 KB | 130 KB |
| 20 / 100 / 300 `if`-`then`s | 211 / 617 / 1,590 KB | 247 / 796 / 2,133 KB | 238 / 753 / 1,993 KB |
| 300 fields asked inside | 3,505 KB | 4,116 KB | 4,066 KB |
| 1,000 rows, ten `if`s | 124 MB | 134 MB | 124 MB |

**Can two alike types differ in something a value shows?** Tried: every time `Alike` took a type as one already seen, Strict, Template, family, C# class, the kind's class and the face of the two were compared. 174,334 pairs on security's file and 579 over the schema suite (2,396 tests, the 6 red all S8xx): **no difference**. By reading, the same: what `whole` makes goes through `Typed`, never strict and never a template, and the one type a program declares for a value is the first of its set.

The naming points of finding 2 are mended (`Key`, `_schema`, `Numbered`). Finding 3 stays, as the architect said. Cosmetic: `_whole[key] =Typed(…)` and `_type[key] =Never(…)` miss a space (`schema/whole/this.cs`).
