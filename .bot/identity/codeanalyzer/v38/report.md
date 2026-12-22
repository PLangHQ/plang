# codeanalyzer v38 — bench d1af0830b against 8229c1640 (decisions 122–124: `Resolve` forms a goal-relative path at birth)

Verdict: **PASS**, no finding. A B A B at load 2.7–3.0, parts birth + request, no rest (the diff doesn't touch the store). Rows (sub birth · root birth · sub request app · root request app · held MB 0/1k/2k/3k):

| Run | Sub birth | Root birth | Sub request | Root request | Held (root) |
|---|---|---|---|---|---|
| C1 d1af0830b | 0.19 ms, 51 KB | 19.00 ms, 2205 KB | 1.17 ms, 234 KB | 26.00 ms, 3647 KB | 1.6 → 2.1 → 2.1 → 2.1 |
| B3 8229c1640 | 0.15 ms, 51 KB | 13.98 ms, 2203 KB | 1.04 ms, 234 KB | 26.11 ms, 3602 KB | 1.6 → 2.1 → 2.1 → 2.1 |
| C2 d1af0830b | 0.22 ms, 51 KB | 12.59 ms, 2212 KB | 1.07 ms, 234 KB | 26.62 ms, 3644 KB | 1.6 → 2.1 → 2.1 → 2.1 |
| B4 8229c1640 | 0.15 ms, 51 KB | 14.26 ms, 2210 KB | 1.76 ms, 233 KB | 28.26 ms, 3601 KB | 1.6 → 2.1 → 2.1 → 2.1 |

- **Birth bytes** (sub 51 KB, root 2.20–2.21 MB, request-app 233–234 KB) identical: the birth costs no memory.
- **Root request KB** is +43–45 KB on C (3647/3644 against 3602/3601), the only repeated difference: +1.2%, inside the ±120 KB band, and both C runs agree, so it is real but small: the paths a request's goal forms at birth. No leak: held memory is flat and the same (2.1 MB at 1k, 2k, 3k).
- **Times** are inside noise: root birth 19.0 / 12.6 ms (C) against 14.0 / 14.3 (B) goes both ways, so it is the load, not the change; sub birth 0.19 / 0.22 ms against 0.15 is a hair over the ±0.02 band in both C runs (+0.04–0.07 ms): a path formed per birth, below anything a request would notice. Root request ms 26.0 / 26.6 against 26.1 / 28.3: same.
- Worth watching, not a finding: sub birth +0.04–0.07 ms in both C runs. If it grows with stage 5, look at `Resolve`.
