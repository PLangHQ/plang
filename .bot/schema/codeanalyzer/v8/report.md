# schema v8: decision 29, a write to a member in Release

Bytes allocated for one `Set` of `%d.name%` on a plain dict, 2,000 a run, the best of 30.

| | d200c5ae4 (runtime2 before `sensitive`) | a9fe0e380 (the merge) | schema b8cbe7961 |
|---|---|---|---|
| Release, tiered PGO off and on | 1,272 | 1,272 | 1,272 |
| Debug | 3,896 | not run | 4,040 |

The 128 bytes are not there in Release: 29 is the debug build's alone. In Debug the read and a write to a root name are 16 B
more on schema than before, so of the 144 B here 128 are the member write's. A read is 0 B in Release; `%text%` written is 720 B in all three.
