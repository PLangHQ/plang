# schema — codeanalyzer

**Version:** v6 (decisions 54, 56 to 75, 79, 52's `==`; code at d48ecb1b5)

**State:** **FAIL**. `v6/report.md`. Earlier: v4 (review), v5 (mutations).

## What this is
A type can say what is in a value: `set %data% = %data% as createUser.schema.json` checks it and makes it one.

## Open
- `Coin`'s null is read by each caller; the two in `type/list/this.cs` drop it silently.
- What a dict answers for a name it doesn't hold is composed in `null.Get`, `dict.Get` and `dict.Field`.
- Untested: depth of a type held as a value; `uri`'s whitespace and control checks.
- Run the bench at the branch's end (59). Part 2 comes next from the coder.

## Code example
```
set %t% = {name: "dict", kind: {name: "path"}}   then  as %t%   ->  refused
set %t% = {name: "dict", kind: "path"}           then  as %t%   ->  a dict, values unchecked (the bug)
```
