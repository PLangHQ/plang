# schema — codeanalyzer

**Version:** v4 (stage 1 to 266bbcac3; stage 2 part 1, 4204810e4)

**State:** **FAIL**. `v4/report.md`.

## What this is
A type can say what is in a value: `set %data% = %data% as createUser.schema.json` checks it and makes it one.

## Open
- Decision 57 (closed list in `type.Create`, depth 64, the "empty" message): look at rows 45ab, 45ac, 28c when in.
- A list action on an unsent list says "is a list, not a list".
- `format: uri` takes a trailing newline.
- Birth: +15 KB told by type and in the backlog; the rest shows only at the first birth of a process. Closed on the
  architect's criterion once they read v4.

## Code example
```
set %t% = {name: "dict", kind: {name: "path"}}
set %x% = {k: "hidden"} as %t%          ->  %x.k% is the path /hidden (wrong: refused)
```
