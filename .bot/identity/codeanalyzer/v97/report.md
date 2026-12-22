# v97 — decisions 192, 193, 195, 196, 197 (`identity-store`, production code at 3640856aa)

Verdict: **PASS.** Nothing blocks the tester. Pattern checks: IsStore is the one place that compares the stores' name (pattern: one door); a birth fact is computed once (`_top`); the choice's members are made on the first ask (11); no second answer left (IsMachine answers the drive's `system` once).

## Bench (9027555c7 against identity at 2f4a9347b, A B A B, plus a clean rerun of A: the first A overlapped the coder's build)
Birth, request and `plang --test`; no rests (no store or held-memory path changed).
- sub birth 53 = 53 KB; root birth 2220/2226/2225 vs 2220/2230 KB; sub request 245/243/245 vs 246/246 KB (1.07–1.11 vs 1.09–1.10 ms); root request 4081 = 4081 KB (24.1–24.4 vs 24.0–24.2 ms); held 1.6 → 2.2 → 2.2 → 2.2 on both; `plang --test` 6.0–6.2 s on both. All inside their bands: the `IsStore` cut, the new `Places` and `origin.Filesystem` cost nothing measurable.
- Choice read (`Member`) by a throwaway probe, 4-value enum, 200,000 reads: old `Enum.Parse` 116–198 ns, 24 B; the `GetValues`/`Format("D")` form in 9027555c7 714–1704 ns, 312 B. Taken as a nit; the architect then made `Member` one lookup in a lazily built dictionary (a9fad6c6e), read here: built whole before it is published, read only after, the same answer for every app. Not re-measured.
- Against v94's rows (runtime2 4fb4d5043): root request 4081 vs 3629 KB and root birth 2220–2230 vs 2197 KB stay as accepted under 190.

## Mutations (in my own worktree, each reverted, trees clean). Each turned red only its own pins.
- **permission check:** `Verbs.Contains(verb)` dropped → 3 `APermission_LetsOnlyItsVerbs`; identity compare → 3 `APermission_IsOnlyForItsApp`; `given.Covers(place)` → 3 `APermission_CoversOnlyItsPath` and `AGlobPermission…(*, False)`; the giver compare → `AStepsPermissionForEtc…`, `AHeldPermission…(another signer)`, `APermissionNotSignedByTheAppThePathIsIn`.
- **glob:** a single star crossing a separator → 3 `AGlob_Covers` and `AGlobPermission…(*, False)`; the first `?` as the start of `rest` (made the last) → `AUrlsWildcard_IsAStarBeforeItsQuery`.
- **path gate:** `named &&` dropped → `AProgramOutsideTheApp_StartsUnasked…(%program%, False)`.
- **stores (192):** sqlite's three suffixes dropped → the 3 `AFileOfTheDatabaseALink_IsRefused`; `IsStore`'s `Split(':')` and `TrimEnd('.', ' ')` dropped → the 4 `TheStoresNameAsADiskOpensIt_IsTheStores`; `IsStore => true` of the store kind removed → `LinkedStoresTests` hangs (counted caught; see the nit).
- **top of drive (193):** `goal.Under`'s `//` guard dropped → `AGoalIs_WhatItsPathSays(//system/x.goal)` and `(//setup/x.goal)`; ValidatePath's top-of-drive rewrite off → the 3 `TopOfDriveTests`; `Fill`'s `IsTop` early return can't be pinned (nothing may be written to `/`): read, correct.
- **choice (a9fad6c6e):** `Member` back to `Enum.Parse` → 6 `ChoiceMemberTests` and 3 `GiveOptionTests` (`write, delete`, `read, delete`, `7`).
- **URLs (195, 196, 9ccc6a5c4):** `Glob: null` dropped in `PermissionDenied.Request` → the 3 `APathWithAWildcard_AsksNobody_AndSaysWhy`; the `IsStore` line in `Check` removed → `ACheckOfAStore_IsStoreDenied_AndAsksNobody`; `Relative(context)` in the refusal dropped → the `AUrl_IsAskedForAndKept…` cases (userinfo, `..`, punycode); IPv6 brackets and the interface scope's case (lowercased) → `AUrlsAddress_ReadAgain_IsTheSame` ([::1], [fe80::1%25eth0], [0:0:…:1]) and `TwoUrls_ThatDifferInCaseOrInterface_AreTwoPlaces`.
- **Equivalent mutant:** `|| base.Standing` in the store kind changes nothing: `base.Standing` starts `!IsStore` and the store kind's `IsStore` is true, so it can never be true. The rule stands on `IsStore => true`; the fallback line was redundant (and is gone).
- `Comparison` on path can't go red on Linux (it is `RootComparison` for a file, ordinal elsewhere): read only, consistent with `Equals`/`GetHashCode`/`IsUnder`.
- The combined batch also turned unrelated classes red (GoalTests' other tests, HttpPathTests) because several mutations ran together, and those classes are green unmutated (checked); each pin above was attributed by name.

## Findings
None blocking.
- **Nit:** `TheAppsDatabaseALink_IsRefused` hangs, instead of failing, when the refusal of a linked `data.sqlite` is missing (my run was killed by hand). A per-test timeout would turn a regression into a red.
- **Nit:** a URL's `Glob` is rebuilt on each ask (the file's was cached): small.
- **Unverified, left out by decision:** a macOS HFS+ disk that drops ignorable code points in a name (security: only old HFS+).
- 197 is exactly the `store` → `parent` rename in the surface golden, one line.

Next: the tester.
