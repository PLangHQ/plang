# Bench: a9c694df2 against runtime2 3911f1222

No build, sweep or 300 s rests (the architect's cut). Rows are in `Tools/Bench/record.md`. TieredPGO off.

## Verdict: two numbers are outside their band and no decision gives a reason

| Number | runtime2 (3 runs) | branch (3 runs) | band |
|---|---|---|---|
| Root request, KB each | 3613, 3614, 3614 | 3714, 3704, 3721 | ±3 |
| Root birth, KB | 2130, 2129, 2134 | 2161, 2177, 2165 | ±25 |
| Sub request / sub birth, KB | 209-211 / 41 | 211-213 / 41 | same |
| Time, birth and request | | | A B A B: no difference |
| Held MB at 0/1k/2k/3k | 1.5, 2.1, 2.1, 2.1 | 1.6, 2.1, 2.1, 2.1 | flat |
| `plang --test` | 4.1 s (381) | 4.2 s (393) | same |

The first pass read root birth 13.05 against 18.76 ms; alternated it is 17.00/13.81 against 13.35/14.13: noise.

## Per ask (a small file, 5,000 asks; C# probe, deleted)

| Ask | runtime2 | before 67 (313a6ba10) | 4c026bf19 | a9c694df2 |
|---|---|---|---|---|
| `exists` | 5,240 B, ~17 us | 7,361 | 7,753 | 7,801 B, ~39 us |
| `read` | 9,169 B, ~80 us | 10,897 | 11,289 | 11,337 B, ~97 us |
| `pour` | 6,241 B | 9,033 | 9,519 | 9,277 B |

Parts of `exists`' +2,560: the gate's answer alone +801 (`Authorize(read)` 4,864 → 5,665); what follows it (the answer
opened, the stat, the look) about +1,320 up to 66; the folder held open (67) +392; 68-70 +48. So 70 itself costs little:
the hold came with 67. The root request's +100 KB fits some 40 such asks, but I have **not** counted them.

Reason or cut: the gate's judging of the place and the look at where the file is are what the branch is for; a row in the
decisions saying so settles it. I see no cut I can name without profiling further.

## The repo listed and copied (9,407 files; `.data` folders left out, the gate refuses them on both)

| | runtime2 | branch |
|---|---|---|
| list, recursive | 245-334 ms, 88.5 MB | 203-300 ms, 43.7 MB |
| copy of the folder | 5.5-7.3 s, 229.5 MB | 3.6-4.8 s, 188 MB |

Both better. One entry fewer on the branch: the linked folder is gone through once (60).
