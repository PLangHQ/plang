# v101 — identity-check 499b71b86 (decisions 202, 203; the auditor's v1)

Verdict: **PASS.** Read: d1349d372, 9c3c2f1f2, 5aacf9cd0, c82209568. Bench not run: the new lines in `Check` are a `Standing` test (string compares) before any store read, and the gate's own ok never reaches them.

## 1. A third way for the gate's own place to be landed again
By reading, none. `Check` lands a place only when `place.Standing(verb)`; the gate returns ok on the same `Standing` before it ever calls the check, so a place the gate hands (an entry it found with `Spot`, or a place outside) is never `Standing` and is never landed. Mutation: landing every place (`if (true)`) turns red exactly `AMoveOntoALinkOutsideLeadingIn_IsRefused` and `AMoveFromALinkOutsideLeadingIn_IsRefused`, nothing else.

## 2. `ASnapshotHeldPastItsSignaturesEnd_IsRefused` and its 3 seconds
Safe. The window only has to hold from the sign to the *start* of the first resume, because `Expired` is asked there, before the restore. Measured with a throwaway stopwatch (reverted): sign 45-70 ms, sign+read 46-71 ms, and the resume itself 4.2-5.7 s, longer than the window — which doesn't matter, as the check came first. Also run with 24 busy loops (load 27): sign+read 54-58 ms, 21 of 21 pass, twice. A margin of about 50x; I would leave it at 3 s. The wait loop after it polls to the end, so the red side has no timing hazard.

## 3. The two older tests
- `APermissionGivenKeptAndReloaded_IsTheSamePlace`: still proves its name (the kept row is the same path, `Equals`, and now `Covers` the place); the added `Covers` assertion has a pin for its false side in `APermission_CoversOnlyItsPath`.
- `AMovedApp_KeepsItsPermissionOnAPlaceInItsFolder`: still proves it: the row reloaded in the moved folder resolves to `moved/own/data.txt`, covers `/own/data.txt` and not `/own/other.txt`. `Covers` always true turns it red (with the glob and URL tests that pin it).
Neither asks `check` any more, since an own-folder check is ok with no permission; that is the reason, and the names say "kept", not "checked".

## Mutations (own worktree at 499b71b86, each reverted, tree clean)
- the landing `place = found;` dropped → `ALinkToTheStores_IsDenied` red (its own pin), with the two link-leading-out tests.
- landing always → the two move tests (above).
- `Covers` always true → `AMovedApp_…`, `APermission_CoversOnlyItsPath`, the glob and URL-wildcard rows.

## Nit
`PermissionDenied.Request` builds `"Permission denied: {verb} {path.Absolute}"` again by hand for the unlegible folder, a prefix the constructor already writes; the constructor taking the reason alone would hold it once. Not blocking.
