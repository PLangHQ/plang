# sensitive — codeanalyzer

**Version:** v5 (v1 stage 0, v2 stages 1a+1d, v3 stage 1c, v4 the table, v5 31 + 33 + 1b)

## What this is
A secret (`sensitive`: a key, a password) must be used as what it is, or the step stops; shown, it is `****`.

## What was done
- v1–v4: a secret property in clear (31), `join` and `as text` giving plain `****` (33, 34), an unpinned check on an
  asked key, the table of every place that makes text or bytes (37).
- v5, 31 + 33 + 1b: FAIL, small. The 1b places hold. Open: `Index.cs:57` and decision 40 have no test, a secret as
  a `separator` joins as `****`, plus three lows. See `v5/report.md`.

## Code example
```
list.join(ListName=%list%, Separator=%password%)  ->  "a****b"   (should stop)
```

## Next
The coder's fixes, then stage 2's review (decisions 20, 30, 39, 41, 45). The branch must not merge between 1c and
stage 2 (39).
