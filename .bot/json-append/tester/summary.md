# tester summary — json-append

**Version:** v1. **Verdict:** FAIL: half-read rows. Details in `v1/result.md`.

**Next:** on the new hash run `v1/program/Start.goal` with a 2 GB cap (`DOTNET_GCHeapHardLimit=0x80000000`); want 0 bad reads.
