# v21: cbef1e44b — PASS

v19's two findings are fixed.

## 1. The write

- Both reduced files are refused now, naming `a.r`, as before c2efe27f0.
- A third shape the fix also closes: the applying parts refuse the value and another part takes it. Before: taken as `{a: {p: {}, r: x}}`, `p.q` gone. Now refused.
- The 19 seeds: 12 are left, and **none lacks a place `as` has** (checked path by path). Each either holds more than `as` does, or has text where `as` has a number (`"7"` for `7`), where another part answered than the one that converts it.
- 5,000 files: 18,699 writes taken (18,703 before), no new kind of difference.

## 2. The deep body

Arrays and objects, 55 to 68 deep, alone: 63 reads back now. 65 and up can't be read as sent either, and save as before. Wrapped in a list, or signed, is as before (`from-outside`).

## Past `Raw` without the check

Nothing got past. 40 bodies (two values, comments, trailing commas, a byte-order mark, NUL, raw tab, bytes that are no UTF-8, in a value, a name and outside, cut escapes, odd white space): every `.plang` file written is json and reads back the same as sent, before and after the fix.

One thing, the same before the fix: a json held as a **text** with a lone surrogate in it (`{"a":"\ud800"}` from a program's own string) stops the save with `ServiceError`, ".NET's Cannot transcode invalid UTF-16". A body from bytes can't hold one.

## Cost of a 6.7 MB body, a save

| | before | cbef1e44b |
|---|---|---|
| from bytes, good | 67 MB | 67 MB |
| from bytes, broken | 141 MB | 128 MB |
| held as text | 40 MB | 53 MB |

The text one is the two new byte copies (`IsPasted`, then `Nesting`), by reading once each for the hash and the file. Not worth a change unless big text-held bodies turn out to matter. Times moved with the machine's load; nothing to read from them.

## Gate

At the tip: Runtime, Data, Types, Wire and Generator green; plang --test 381 of 389, the two known fails. Modules 147 red of 5,127. Newly red since my c21b30d14 run: S807 (v19) and 25 rows of S523, S526, S527, S529, S530, S531, all added after f91328532 and as red without this fix (stage 5, not built).

## Not done

- No mutations. Rows 8v and 25a were written red before the fix.
- Tools/Bench: not run; nothing here is on a birth or request path.
