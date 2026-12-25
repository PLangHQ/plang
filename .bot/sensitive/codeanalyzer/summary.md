# sensitive — codeanalyzer

**Version:** v19 (v1-v10 the stages and 31-79; v11 80-83, v12 84-86, v13 88-90, v14 91/93/94, v15 96-100, v16 101, v19 105/106)

**State:** v19 (80fba9e53, decisions 105/106: `View.Bare`, `Sends`, `HoldsSecret` out): **PASS**, the branch's last
commit of code. Backlog, not this branch's: a failed `archive.pack` to an existing file removes it (`v19/report.md`).
Before it, v18 (efefcc6ba, 3978eac6d, bench at cc27a4a07 against runtime2): **PASS**, the last check before the
architect asks Ingi about the merge. v17 (d6cefe3c5) PASS; v15's findings are closed (json to a url stays, 102).
92 (a secret in a `.plang` file) waits for the file format (97). The older sections below are from early versions.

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
