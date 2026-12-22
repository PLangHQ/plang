# v94 — bench of f70c7cbaf (identity tip at the time) against the parent tip

**Does anything open block the merge, apart from the sqlite crash?** Nothing blocks it yet; two numbers need their source (bisect pending). The root request app is +452 KB / +3.7 ms over the parent, outside its bands (±120 KB, ±1 ms). This diff adds none of it (13b59160e 4080 KB → f70c7cbaf 4081 KB). About +260 KB is the os `PermissionDenied` event (v92; the handler goal is not read at app start: `HandlePermissionDenied` is found only in `Default.Request` at a refusal; the event's read and bind are ~180 KB once per process, decision 190). The other ~+145 KB (a9c664818..c315cfe15 ~+95, the 178 round ~+45) and the root birth +28 KB are not explained yet.

Verdict: **PASS** for f70c7cbaf (reviews of 178-188, 73c2a24bf, f70c7cbaf were sent with mutations); the bench result above is the one open item.

## Bench: A B A B, `BENCH_REST=300`, all parts, 4fb4d5043 (runtime2 tip, the parent) vs f70c7cbaf, one sitting, load 2.6-2.8

| | parent A | f70c7cbaf B | parent A | f70c7cbaf B | band |
|---|---|---|---|---|---|
| sub birth | 0.13 ms, 54 KB | 0.16 ms, 53 KB | 0.12 ms, 54 KB | 0.16 ms, 53 KB | ±5 KB: ok |
| root birth | 12.6 ms, 2197 KB | 13.4 ms, 2226 KB | 13.1 ms, 2197 KB | 13.5 ms, 2225 KB | ±25 KB: **+28/+29, just out** |
| sub request | 0.97 ms, 237 KB | 1.00 ms, 245 KB | 0.95 ms, 236 KB | 1.04 ms, 245 KB | ±10 KB, ±0.15 ms: ok (+8/+9) |
| root request | 19.5 ms, 3630 KB | 23.2 ms, 4081 KB | 19.3 ms, 3629 KB | 23.0 ms, 4081 KB | ±120 KB, ±1 ms: **+452 KB, +3.7 ms** |
| held MB, 300 s rests (root) | 1.5→2.1→2.1→2.1→1.9 | 1.6→2.2→2.2→2.2→2.0 | same | same | flat (last three within 0.2): ok |
| plang tests | 3.8 s (315) | 8.7 s (324) | 3.4 s (315) | 7.2 s (324) | 9 more tests; time not comparable |
| C# sweep | 33.5 s | 79.1 s | 36.8 s | 63.7 s | red: Modules, the known one, both sides |
| build | 50.8 s / 9.6 s | 41.8 s / 10.0 s | 42.6 s / 9.2 s | 45.2 s / 10.2 s | ok |

- **Held memory is flat** at 300 s rests on both sides: no growth with the request count (store and the per-client `Lazy` do not leak).
- **Sub request +8/+9 KB, +0.05-0.09 ms**: inside both bands but at the edge of the bytes band. 188's added `Identity.Sign` step and 73c2a24bf's `Lazy` per client are the diff's only request-path changes; request bytes for the sub app at 13b59160e were 245 KB too, so they add nothing there.
- **Root request**: the jump is not from 186/188/73c2a24bf. History: parent 3629; c39d37d0c 3673; a9c664818 3934 (v92 bisect: the os event files, +243 KB); 13b59160e 4080; f70c7cbaf 4081. So ~+260 is v92's event, ~+145 came in between (the 178/179 round), and this diff adds ~1 KB. Time follows bytes (+3.7 ms).
- **Root birth +28 KB** (band ±25): the coder's fix f4c70e19a is already inside f70c7cbaf, so the +28 is not the fix pending; its source is open (bisect f4c70e19a^, f4c70e19a, f70c7cbaf).
- Rows are in the scratchpad (`abab6.rows`); not added to `Tools/Bench/record.md` (run.sh's rows discarded by the script).

## Open, with an owner
1. Root request, the ~+145 KB not explained by 190: bisect a9c664818..c315cfe15 (fcd86af8f, e8f538fd6, c315cfe15) and the 178 round.
2. Root birth +28 KB: bisect f4c70e19a^, f4c70e19a, f70c7cbaf.
3. The sqlite NRE: lean probe, 18 of 25 runs clean, 7 left; the backlog entry predates 180, so 180 is cleared.
