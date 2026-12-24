# sensitive — codeanalyzer

**Version:** v10 (v1 stage 0, v2 stages 1a+1d, v3 stage 1c, v4 the table, v5 31 + 33 + 1b, v6 56 + 50, v7 58 + 59 + 48 + Send, v8 stage 2, v9 66-76, v10 77-79)

**State:** v11 (80/81/83) PASS. v12 (84-86 at 171639b7a) FAIL on one line: the number `Holds` in
`type/item/this.cs:469` still calls `row.Value()`. Next: the coder, then a look at that commit only. For the
architect: `DynamicData` is built only by tests.

## What this is
A secret (`sensitive`: a key, a password) must be used as what it is, or the step stops; shown, it is `****`.

## What was done
- v1–v4: a secret property in clear (31), `join` and `as text` giving plain `****` (33, 34), an unpinned check on an
  asked key, the table of every place that makes text or bytes (37).
- v5, 31 + 33 + 1b: FAIL, small. The 1b places hold. Open: `Index.cs:57` and decision 40 have no test, a secret as
  a `separator` joins as `****`, plus three lows. See `v5/report.md`.

- v6, 56 + 50 at 666c23525: 56 holds and is pinned. FAIL on 50: a required option nobody gave is no longer an
  error by accident, so `goal.call` and `condition.compare` answer ok and five actions throw. See `v6/report.md`.

## Code example
```
goal.call()      ->  ok, calls nothing        (was CreateItemDeclined)
setting.save()   ->  NullReferenceException   (was CreateItemDeclined)
```

## Next
The coder's fix for v6, then stage 2's review (decisions 20, 30, 39, 41, 45–58) and a relay bench of 52 against
runtime2 at low load. The branch must not merge between 1c and stage 2 (39).
