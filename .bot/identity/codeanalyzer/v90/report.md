# v90 — e937dcd8b (merge ccd76c129), G3 against v89 (security bar)

Verdict: **PASS.** Next: tester. Throwaway probe (deleted), one announced mutation (reverted), trees clean.

`IsStore(filesystem)` slices the asker's root off a place inside it (`IsUnder(root) ? Absolute[root.Length..] : Absolute`), then asks for any `.data` part, case-blind.

## Checks
- **Slice vs case.** `IsUnder` is `Holds`: the place starts with `root + separator` (or equals the root) under `RootComparison`; `OrdinalIgnoreCase` is char-wise, so a match is the same length as the root: the slice cannot land mid-part. The remainder starts at a separator or is empty.
- **Trailing separator.** `Root.App(proj)`, `proj/`, `proj//`: `root.Absolute` is the same normalized text in all three (probed); own file OK, own store, `.DATA`, `s/.Data/k` StoreDenied, `proj` itself OK. `Holds` also takes a folder that ends in a separator whole.
- **Root `/`.** `Holds` returns `under = "/"`; every absolute place is under it; the slice at length 1 leaves the rest, so every `.data` part counts — right, nothing is an exemption. Not run (a test app can't be rooted at `/`); from the code.
- **The v89 hole.** Root `<t>/x/.data/proj`: x's real store, `x/.data/other/k` and `proj/../setting/…` are all StoreDenied now; own file OK.

## Mutation (announced, reverted)
Shared-prefix exemption back in `IsStore` → `AnAppInsideAnotherFoldersStores_ReachesNothingOfThem_AndAsksNobody` red, the other 10 green.
`StoreDeniedTests` 11/11, `PermissionCheckTests` 30/30, `SameRootSubAppProbeTests` 5/5, `SubAppFullPassProbeTests` 21/21.

## Notes (low, no block)
- A place outside the root counts every part, so an os folder lying outside the root under a folder named `.data` (e.g. `~/.data/plang/os`) reads as a store to the os clause of `Standing`: an app whose os folder is there can't read its os goals. A standard install (`/usr/share`, `~/.plang`) has none. The fix, if wanted, is the same slice for the os folder; not run.
- Not verifiable here: a case-blind filesystem (Windows, macOS) with a root and a place typed in different case; on Windows `RootComparison` is ignore-case, so `Holds` and the slice agree by the argument above.
