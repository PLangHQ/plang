# codeanalyzer — two-answers

**Version:** v1 (in progress: waits for the last hash).

**What this is:** the one review of two-answers: `file.append`, limits on HTTP answers, whole-number indexes, url exists/stat redirects, hash forms, and a folder move to another disk.

**What was done:** all touched production files read whole at 146a4d986; findings in `v1/report.md`. No blocking finding in what is final. The branch's tests each went red when its fix was broken (announced, reverted).

**Next:** when the architect sends the last hash, read `kept` (the old target's delete through `Take`, a new argument on `Move` that needs Ingi's yes), run the bench once (`birth request` and what else `run.sh`'s header names, no 300 s rests), write `v1/verdict.json`.

**Example (finding 1):**
```
try { foreach (entry) delete }   // one that can't go leaves all the rest
foreach (entry) try { delete }   // only that one stays
```
