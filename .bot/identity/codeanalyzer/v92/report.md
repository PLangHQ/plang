# v92 — bench for D (a38cdfbe6), D2 (1b1ea5d73) and G (e937dcd8b, a9c664818)

Verdict: **PASS** with one note. Run at load 2.99 (`DOTNET_TieredPGO=0`, birth + request), `a9c664818`, vs the last identity row `c39d37d0c`.

| | c39d37d0c (row) | a9c664818 |
|---|---|---|
| root birth | 0.16 ms, 52 KB | 0.16 ms, 52 KB |
| sub app birth | 14.64 ms, 2180 KB | 13.81 ms, 2178 KB |
| sub request app | 1.15 ms, 235 KB | 1.14 ms, 249 KB |
| root request app | 27.74 ms, 3673 KB | 24.33 ms, 3934 KB |
| held MB (root) after 3,000 | 1.6 → 2.1 → 2.1 → 2.1 (flat) | same |

Birth bytes and times are in band; held memory is flat (no growth with the request count). Request bytes are up: +12 KB (sub), +260 KB (root, 7%). Times are inside the band.

## Where the bytes come from (A B A B and a bisect, same sitting)
- **The name check (`IsStore`)**: `IsStore` returning false at once, A B A B, root request 3917/3922 vs 3932/3937 KB: about **15 KB**, 0.4%. Not the cause.
- **Bisect of the request bytes** (bytes are stable with PGO off): `c39d37d0c` 237 / 3673; `86d6a1d2a` 3673; `9c7c5280c` 3674; `849e0258f` 237 / 3673; **`a38cdfbe6` (D) 237 / 3673 — D itself adds nothing**; `e2c022845` 248 / 3916; `6aa264fbf` 3907. The step is `e2c022845`'s merge, which brought in the builder's `e3f4964a5` — *the os event `PermissionDenied` and the handler `HandlePermissionDenied`, built* (`os/system/event/PermissionDenied.goal` + `.pr` 155 lines, `os/system/permission/HandlePermissionDenied.goal` + `.pr` 821 lines) — and `7000833e4`. No coder commit in D, D2 or G moves the bytes.
- So the number is explained by decisions 172/173 (the os event and its handler are new files every app reads), not by the code under review.

## Note (pattern 11, eager placement)
A request app that never meets a refused path pays +243 KB (root) for the event and the 821-line handler `.pr`. If the handler goal is read when the app starts, rather than when the event first fires (the first asker loads it), that is the smell; I did not trace where the read happens. The architect's call; held memory is flat, so it is a per-request cost, not a leak.

## Not run
Birth was measured once at this commit (load 2.99), not A B A B; the rows bytes are stable with PGO off. No sweep rest (`BENCH_REST`): the diff touches no store or pool. The "root request ms" of the backlog is the root request row above (24.33 ms, vs 27.74 ms on the last row; the same-sitting baseline at `c39d37d0c` gave 23.28 ms).
