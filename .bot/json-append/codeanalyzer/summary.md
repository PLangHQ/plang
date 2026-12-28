# codeanalyzer — json-append

**Version:** v1 (waits for the bench).

**What this is:** `append` to a `.json` file adds to its list, and one file is written by one step at a time.

**What was done:** the production diff `4aee30b31..12b1d52a0` read; unusual json files probed. No blocking finding (`v1/report.md`).

**Next:** when the load falls: see the lock and put-back tests go red (announced, reverted), run the bench (`BENCH_SKIP="build"`), compare with `last-answer`'s tip row (it also covers `two-answers`), write `v1/verdict.json`.

**Example (finding 1):**
```
catch { put the old end back; throw; }                  // putting back can throw, and then says nothing of the file
catch (first) { try { put back } catch { say the file isn't as it was, with first as its cause } throw; }
```
