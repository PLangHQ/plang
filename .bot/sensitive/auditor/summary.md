# auditor: sensitive

**Version:** v1. **Verdict:** PASS at d6cefe3c5 (parent runtime2 d200c5ae4). Next: docs.

**What this is:** a step that uses a secret gets its characters or stops; only a showing gives `****`.

**What was done:** `View.cs` read whole, the senders traced, the locked core additions checked against the decisions,
the gate run, six mutations. Details in `v1/result.md`.

**Open:** url-error hiding has no test; `View.Bare`/`Whole` and `stream.Sends`/`HoldsSecret` need Ingi's yes or a reason
they don't; `.pr` format written from a step sends the variable's name (older, backlog).

**Example of the gap:**
```
http.request(Url="http://%password%.invalid/")   → "...http://****.invalid/ failed"   (no test holds the ****)
```
