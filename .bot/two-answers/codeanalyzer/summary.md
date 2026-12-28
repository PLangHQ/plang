# codeanalyzer — two-answers

**Version:** v1, done. **Verdict: PASS** at 54bbe1310.

**What this is:** the one review of two-answers: `file.append`, limits on HTTP answers, whole-number indexes, url exists/stat redirects, hash forms, and a folder moved to another disk or over another folder.

**What was done:** the 16 touched production files read whole, then the three commits after the review. No blocking finding (`v1/report.md`). The tests of the fixes checked went red when the fix was broken (announced, reverted). No bench: Ingi, 2026-12-28 (architect's decision 13); json-append's bench row covers these changes.

**Left open:** the report's backlog lines and its two last small finds. Nothing to do on this branch.

**Example (finding 1, fixed in f27edbb4f):**
```
try { foreach (entry) delete }   // one that can't go leaves all the rest
foreach (entry) try { delete }   // only that one stays
```
