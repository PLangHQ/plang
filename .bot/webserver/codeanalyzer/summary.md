# webserver, codeanalyzer

**Version:** v7, stage 2 run 2 (the fixes after v6, to e43450d3e). **Verdict: FAIL, the coder** (nothing for the builder).
Details in `v7/report.md`.

**What this is.** Plang answers on the web: what a visitor sends, the answer's status, headers, cookies and redirect,
what a visitor is told of an error, and goals before and after a request.

**What was done.** Read the coder's answer to v6, probed its edges with a throwaway C# test (deleted), compared with the
old `after.cs` line, benched birth and request. v6's four findings are closed; the first one's fix (my proposal) loses
a failed step's error.

**To fix**

1. `event/on/after.cs:37`: report a failure before a returning answer replaces it (tried).
2. `webserver/type/request`: the visitor's refusal is known by comparing with the last one kept: make it a kind of error.
3. Architect: the decisions row for run 2's +40 KB (`coder/v8/result.md`).

**Example**

```csharp
if (answer.Returned && !result.Success) await context.Actor!.Channel.Report(result);
if (!answer.Success || answer.Returned) result = answer;
```
