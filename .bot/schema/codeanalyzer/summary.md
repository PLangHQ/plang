# schema — codeanalyzer

**Version:** v5 (stage 1 to 266bbcac3; stage 2 part 1, 4204810e4)

**State:** **FAIL**. `v4/report.md` (review), `v5/report.md` (mutations).

## What this is
A type can say what is in a value: `set %data% = %data% as createUser.schema.json` checks it and makes it one.

## Open
- Decision 57 (closed list in `type.Create`, depth 64, the "empty" message): look at rows 45ab, 45ac, 28c when in.
- Decision 58 (`uri` without line breaks, an email's length, the rule asked before the making): review when in.
- A list action on an unsent list says "is a list, not a list".
- Untested: `same` without a list's length or a dict's count; `required` after a refused field.
- Birth: closed (decision 59); run the bench at the branch's end.

## Code example
```
{"const": [1, 2]}        a test for [1] being refused is missing (the count in type/rule/same.cs)
```
