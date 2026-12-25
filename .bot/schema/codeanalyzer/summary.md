# schema — codeanalyzer

**Version:** v2 (fab9cf265, c98db475d part B (a), 8046203f1 part B (b))

**State:** **FAIL**. `v2/report.md`.

## What this is
A type can say what is in a value: `set %data% = %data% as createUser.schema.json` checks it and makes it one, with all
problems in one error.

## What was done
Probes (name a schema file every way; write into a made value; release of request apps; walk cost), `made` mutation,
sweep, bench A B A B, byte bands in `Tools/Bench/record.md`.

## Open, for the coder's next commit (review it whole, decisions 40 to 43)
- A changed value still passes as of its schema. Ruled: `as` always checks; a change drops the schema (43).
- Data picks which schema file is read through a shape's `%…%` (41). Re-run every way in, `../`, outside the app.
- `strict`/`template`/`kind` beside a schema or a file dropped silently (41).
- `make.Leaf` keeps only what a type throws to refuse (43).
- Bench: root birth about +50 KB and root request +42 KB over fab9cf265; decision 41 asks the growth by parts.
- Walk cost after the coder's change: measure in **Release** (43). Before, Debug: 20 fields 68.6 KB; 10,000 x 5 rows
  76,695 KB.

## Code example
```
set %f% = {age: "3"} as u.schema.json
set %f.age% = "abc"
set %g% = %f% as u.schema.json     ->  ok (wrong: must be refused)
```

v1's finding (an image `as text`) is fixed by fab9cf265.
