# v89 — 1bd9fbeb6 (merge 0ccb10dc8), G2 against v87 (security bar)

Verdict: **NEEDS WORK, small** (one low-medium hole, a one-line narrowing). Next: coder. Probes were throwaway C# (deleted); mutations announced and reverted; trees clean.

## v87 findings
1. os `.data` readable — **fixed**: `Standing` is `!IsStore(filesystem) && (IsUnder(root) || IsUnder(os) && read/execute)`. Mutation (old clause shape) → `TheOsStores_AreNotRead` red, 9 others green.
2. app under a `.data` ancestor locked out — **fixed**: probe: own file OK, own store, a nested `…/sub/../.data` and a link into its own `.data` StoreDenied. Mutation (no shared prefix) → `AnAppUnderAFolderOfTheStoresName_…` red.
3. case — **pinned**: mutation (`Ordinal`) → `TheStoresNameInAnotherCase_IsTheStores` red.
`StoreDeniedTests` 10/10, `PermissionCheckTests` 30/30, `SameRootSubAppProbeTests` 5/5, `SubAppFullPassProbeTests` 21/21.

## The shared-prefix rule, probed
Root `<t>/x/.data/proj` (a root app placed by hand), x's real store `<t>/x/.data/setting/data.sqlite`:
- own file OK; own store (`proj/.data/…`) StoreDenied; `proj/sub/../.data/…` StoreDenied (the path is normalized before the parts are read).
- **`<t>/x/.data/setting/data.sqlite` (x's real store) is NOT StoreDenied** — it goes on to the permission module (in the probe it died on the test app's settings, not on the door). Same for `<t>/x/.data/other/k` (the coder's named edge) and for `proj/../../setting/data.sqlite` and `x/.data/../.data/setting/…`. The holder of each (`app.App(place)`) is the asker itself: a root app answers for what lies outside its folder, so the handler asked is the asker's own and its "y" is the asker's own say-so.
- **A "y" there crosses the boundary decision 175 draws.** x's keys are no part of proj; nobody who owns them is asked; the asker's handler (which an LLM-written goal in proj can drive to a prompt) answers for them. The coder's edge is wider than `other/k`: it is every store of every app whose `.data` is in the shared prefix. Sub apps are guarded (`actor/this.cs:165`, never made in the maker's stores); a hand-placed root app is not.
- root that is itself a link: `root.Absolute` is the landed path; via the link and via the real path alike, own file OK and own store StoreDenied. `IsStore` is asked of the landed `place` (`Authorize.cs`).
- a link inside an app into its own `.data`: StoreDenied (landed).
- `give`: judged with the giver's filesystem; the check later runs on the asker's. A give the giver's view passes is still met by the door on the asker's; a give the giver's view refuses and the asker's view would not (a place that is the asker's own file under a `.data` ancestor of the giver's) is over-refused, the safe way. No hole from the mismatch.

## Finding
**1 (low-medium, security): the exemption is for the asker's own files, but the code applies it to any place.** A shared prefix exists for a place outside the root too (`x/.data/…` shares `x/.data` with root `x/.data/proj`), and there it hides the `.data` that is another app's stores. Root-level narrowing: take the shared prefix only when the place is under the asker's root (`IsUnder(filesystem.root)`); for a place outside it, count every `.data` part. Then `proj/a.txt` stays its own and `x/.data/setting/…` is StoreDenied. One condition in `IsStore`; pin: root `<t>/x/.data/proj`, read of `<t>/x/.data/setting/data.sqlite` and `…/other/k` is StoreDenied, a holder saying yes never asked.
(An app whose root is under a `.data` and whose os folder lies in that same ancestor reads the same way: the os clause asks `!IsStore(filesystem)` first, so the narrowing covers it.)

## Mutations (announced, reverted)
1. `Standing` back to the old clause shape: 1 red. 2. no shared prefix: 1 red. 3. case-sensitive: 1 red. Each pin is the one that names it.
