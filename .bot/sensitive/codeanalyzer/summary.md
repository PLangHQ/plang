# sensitive — codeanalyzer

**Version:** v4 (v1 stage 0, v2 stages 1a+1d, v3 stage 1c, v4 the table)

## What this is
A secret (`sensitive`: a key, a password) must be used as what it is, or the step stops; shown, it is `****`.

## What was done
- v1, stage 0: FAIL. A secret kept as a property comes out in clear (decision 31).
- v2, 1a+1d: FAIL. `list.join` and `as text` on a container give plain `****` text, so one secret verifies as
  another (decisions 33, 34). `ui.render` the same by reading (35).
- v3, 1c: needs one test (the asked-key check in `IKey.cs:32`). A program's own header or body carries `****`
  until stage 2.

## Code example
```
list.join ["salt-", %alice%]  ->  "salt-****"   (the same for every secret)
```

- v4: the table of decision 37. One new collision (signing contracts). No decision yet for contracts, `archive.pack`,
  a window's page, `verify`'s `Hash`.

## Next
Stage 1b review, when it is asked for.
