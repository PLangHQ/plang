# codeanalyzer v41 — stage 9, c87786cd2 (a path owns its permission, 126/129)

Verdict: **PASS**, notes. Sweep: Modules baseline red only. `plang --test` 325 total, 323 pass, 0 fail, **1 stale** (`test/plan/identity/module/permission/CheckPermission.test.goal`: the builder's to build), 1 skipped.

## Security (probes: throwaway tests in PermissionCheckTests, reverted, tree clean)
- **Tampered permission:** a given `read` permission, same signature, its `permission` property replaced by one allowing read+write, kept: the check **denies read and write**; the honest row still counts. The signature covers the properties.
- **The gate as read:** `Default.Keep` refuses a Data with no signature of its own (`PermissionUnsigned`), so sign-if-missing can't sign it as the keeper; `Default.Check` counts a row only when `row.Signature` verifies on its own, the signer is `App(place)`'s System, `Covers(place)`, the permission names this app and the verb, and `signature.Expired` is false. A glob wider than its signer's place gains nothing: the holder is chosen by the asked place, so a signer that isn't that place's app never matches. Pinned: changed path, not signed by the place's app, another app's own place, `//etc` from a step, an enclosing (snapshot) signature, reload, moved app. Not probed by me: expiry (the same `Expired` as before).
- **A property holding a signature layer:** `Properties.Read` reads an object whose first key is `@schema` through that schema's reader (`data.WireSchema` is the format's own reserved marker, a dict never holds it: not a shape check). The schema name is any registered one, so a property *can* be `@schema:signature`. Probe: a signed layer spliced in as a property value of an unsigned Data (Store view): decode refused with `DataHashMismatch`, untouched or changed. Inconclusive on acceptance (the outer check may be what refused); in my construction it was not accepted unverified. No reader trusts a property's own `Signature` (only a row's), so even a peeled-unverified property layer can't launder a permission; the same unverified-nested-layer state I flagged in the nested-read view, now reachable by wire. Worth a pin: a signed layer as a property is verified or refused, never held peeled.
- **`give`'s signing door:** `give` signs through `Signing.Sign(new sign{View = Store})` directly, as the snapshot does, because the composed `sign` action drops `View` (`sign.cs:26`'s `View` is internal and not carried). Two doors for one act: the root fix is `View` carried through the composed sign, not a second route.

## Standing review
- **Surface:** access type and actions out, `permission.check` / `permission.give` in (Session gone, stage 5), matching 126/129. Wart: the type is pinned as `app.module.permission.type.permission` (its namespace name), not `permission`, until the terminal ruling: the golden then moves again.
- **What else writes object properties as layers:** only `give.cs:49` sets a non-leaf property (the permission item); terminal sets primitives (`ExitCode`, `Error`, `TimedOut`); `variable/set.cs` copies each property as its value (a layer-read one opened). The writer writes a non-leaf property as its own `@schema:data` layer, a leaf bare; pinned by `PropertyLayerTests`.
- OBP: the access type, `exact`/`glob` kinds and `access.list` are gone, one `path.Covers`; `Permission.Create` reads each field as its type and refuses a missing one (`PermissionInvalid`); a bad verb returns null with the choice's own error (the old nit, unchanged).

## Bench (A 83518d39b, B c87786cd2, A B A B, load 2.6–3.0, no rest; the diff touches data's write)
| | sub birth | root birth | sub request | root request | held |
|---|---|---|---|---|---|
| A1 | 0.24 ms, 51 KB | 20.67 ms, 2197 KB | 1.23 ms, 234 KB | 26.58 ms, 3619 KB | 2.1 flat |
| B1 | 0.18 ms, 53 KB | 14.07 ms, 2188 KB | 1.08 ms, 233 KB | 25.85 ms, 3617 KB | 2.0 flat |
| A2 | 0.23 ms, 51 KB | 18.41 ms, 2194 KB | 1.07 ms, 236 KB | 23.78 ms, 3617 KB | 2.0 flat |
| B2 | 0.29 ms, 53 KB | 19.20 ms, 2187 KB | 1.51 ms, 235 KB | 24.76 ms, 3631 KB | 2.1 flat |
Bytes: sub birth +2 KB on B (53 against 51), inside ±5 KB; root birth −7 to −10 KB; requests unchanged. Times: B1 and B2 straddle A on every column (sub request 1.08 / 1.51 against 1.23 / 1.07; sub birth 0.18 / 0.29 against 0.24 / 0.23): noise. No finding.
