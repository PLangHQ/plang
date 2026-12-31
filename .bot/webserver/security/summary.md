# webserver, security

**Version:** v7, stage 7: long running. **PASS** on `7e54efc2fe`.

**What this is.** A server that stays up: its setup goal runs again when it changes, it counts what it answers, and
only so many goals run at once.

**What was done.** Read the stage's code, probed a live server, ran its security tests. No critical or high. F22, F23
and F24 are closed as ruled. Details in `v7/result.md`; findings in `../security-report.json`.

```
POST route, unsigned, max 1 mb: 17 kb sent, then nothing  ->  its turn is held for request.timeout   (F25, medium)
page of 3 MB, never read                                  ->  the same                              (F26, low)
```

**Open**

- F25 (medium, architect): 16 slow uploads hold every turn.
- F26 to F28 (low): slow reader; numbers a stranger can skew; a guard added on a running server holds a request late.
- F20, F15 (medium): wait for Ingi.
- F21 (low), F1, F4, F5, F8 to F12 (stage 3 and later).

**Next:** auditor.
