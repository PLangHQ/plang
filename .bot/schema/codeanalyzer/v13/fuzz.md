# The fuzz behind v13 (handover to the test designer)

`ZzFuzzTests.cs.txt` beside this is the file as it was run: put it in `PLang.Tests/Modules/App/Modules/schema/`, build
`PLang.Tests/Modules` in Release, run `--treenode-filter "/*/*/ZzFuzzTests/*"` with `ZZ_FROM` and `ZZ_COUNT` (seeds; one
schema file per seed, 6 values each). 2,500 seeds take under 8 minutes on a loaded machine. It writes what it found to a
path in my scratchpad: change that line. It asserts nothing; it lists, per kind of difference, how many and the shortest.

What it asks: a value made by `as` is made again by `as` (same text, not refused); `set %form.a|b% = v` loses no name the
file says somewhere that `as` of the whole value would keep; a refused write whose whole `as` takes.

## Which files are worth making
- **One shape for every place** (`Field`): `a` and `a.p` are objects, `b` an array of objects, `r` an integer, the rest
  strings. With random types per mention, a third of the files are refused as "no value is both", and say nothing.
- Still about 1 in 10 is refused: a `required` naming a field no `properties` has. Harmless.
- `if` asks `const "1"` and `required`; values give `"1"` often (70%), or `if` never holds and nothing is tried.
- Parts at every depth, but rarely below the top (15%), or the files are unreadable when one fails.
- A top with **no `properties`** is what found 1; keep them (65% per name does).
- `maxLength 2` with a value `"long"` now and then makes a part that is tried and doesn't fit.
- Wrong types in 4% of places.

## What it did not find
2 (the `if`/`not` inside a part's field) showed only as "write lost (asks)" mixed with the `anyOf` cases that are by
ruling; `ZzAskTests.cs.txt` is the direct table. A check worth adding to the fuzz: for every name an `if` or `not` says on
a path that was sent, the made value has it.
