# webserver, codeanalyzer

**Version:** v6, stage 2 run 2 (918a8baab..bcad7ca0c). **Verdict: FAIL, the coder** (nothing for the builder alone).
Details in `v6/report.md`.

**What this is.** Plang answers on the web: what a visitor sends, the answer's status, headers, cookies and redirect,
what a visitor is told of an error, and goals before and after a request.

**What was done.** Read the run's C#, followed a redirect's return through every way a goal is run, probed with a
throwaway C# test (deleted), benched birth and request with the held-memory rest (row in `Tools/Bench/record.md`).

**To fix**

1. `event/on/after.cs:37` drops a redirect's return: the page goes on.
2. `%!user.path.query%`'s refusal answers 500, the body's 400.
3. `request/pattern` settles an address by its own copy of `path`'s rule.
4. Root request +70 KB over run 1: tell it by its parts, a row in the decisions.

**Example**

```
now:     if (!answer.Success) result = answer;                     // after.cs: a redirect is lost
fixed:   if (!answer.Success || answer.Returned) result = answer;  // tried with probes
```
