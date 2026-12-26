# schema — codeanalyzer

**Version:** v7 (stage 2: parts 2 and 3, decisions 81 to 92; code at dca1d2d7c)

**State:** **FAIL**. `v7/report.md`. Earlier: v4 (review), v5 (mutations), v6 (54 to 79).

## What this is
A type can say what is in a value: `set %data% = %data% as createUser.schema.json` checks it and makes it one. Stage 2
lets schemas name each other (`$ref`, `allOf`) and choose (`anyOf`, `oneOf`, `not`, `if`).

## Open
- Two parts that apply to one value: the later one's nested object replaces the earlier's, and sent fields are lost
  (`schema/make/this.cs`, `With`).
- `Fit`'s answers are keyed on value objects; a C# dictionary makes a new one at each read, so `anyOf` over it is
  exponential.
- 94 (depth in `not`/`if`, `%a!type%`) is the coder's before stage 3. 83's finding 2 is for stage 4.
- Run the bench at the branch's end (59).

## Code example
```
anyOf: [{x: {a}}]   if k = "1" then {x: {b}}
{k: "1", x: {a, b}}  ->  {k: "1", x: {b}}      a is gone (the bug)
```
