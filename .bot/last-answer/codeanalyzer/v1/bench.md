# last-answer: the bench, at 67aaeae0b

**Nothing has grown.** All parts run (the diff is on the run path and changes a test props file); no held-memory rests,
since nothing here is held by a request app after it ends. Rows in `Tools/Bench/record.md`.

| Number | tip | parent's recorded rows | verdict |
|---|---|---|---|
| Sub birth | 0.15 ms, 39 KB | 39 KB | same |
| Root birth | 16.45 ms, 2183 KB | 2172–2178 KB | inside ±25 |
| Sub request | 1.15 ms, 206 KB | 206 KB | same |
| Root request | 25.67 ms, 3610 KB | 3592–3606 KB | outside ±3: measured again, below |
| Held MB | 1.6 → 2.1 → 2.1 → 2.1 (sub), 0.1 → 2.1 (root) | the same | flat |
| `plang --test` | 4.5 s, 409 pass, 0 fail | | |
| C# sweep | 111.4 s, server GC | not compared with older rows | |
| C# build | 36.0 s clean, 13.0 s incremental | 34–54 s, 10–13 s | inside |

The first build read 68.3 s, over the record's "a neighbour, run it again" line; 36.0 s is the second run.

**Root request, parent (fd2306a4c, built now) and tip in turn, one sitting:**

| | before | tip | before | tip |
|---|---|---|---|---|
| Root request, KB | 3610 | 3609 | 3598 | 3607 |
| Root birth, KB | 2165 | 2177 | 2180 | 2184 |
| Sub request, KB | 206 | 206 | 208 | 208 |

The parent reads 3598 to 3610 by itself, and the tip is inside that. Times overlap too.

**Red in the sweep:** `ATeachingFileThatCantBeRead_…` (the known one) and `ConfirmTemplateTests.EachNumber_…`, which at
this commit still expected `on.error`'s old description; e6198dc42 is the coder's fix, after the measured commit and not
run by me.
