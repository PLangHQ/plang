# webserver, codeanalyzer

**Version:** v8, stage 2 run 2 (the fixes after v7, to 165d23d67). **Verdict: FAIL, the coder** (nothing for the builder).
Details in `v8/report.md`.

**What this is.** Plang answers on the web: what a visitor sends, the answer's status, headers, cookies and redirect,
what a visitor is told of an error, and goals before and after a request.

**What was done.** Read the fixes to v7's two findings (both closed), probed the body read with a throwaway C# test
(deleted), tried the fix below in a temporary edit (reverted), benched birth and request.

**To fix**

1. `webserver/type/request/this.Data.cs:62`: a visitor's `charset=utf-7` escapes the catch, the kept read faults,
   `Close` throws out of `End`: 500, no `after request`, nothing on the error channel. `Read` must never fault.
2. A test for the `AppException` arm (a JSON body with `@schema` is 400; without the arm 500, all green).
3. Architect: the decisions row for run 2's +50 KB (`coder/v8/result.md`).

**Example**

```csharp
catch (System.Exception ex) when (ex is not (System.OutOfMemoryException or System.StackOverflowException))
{
    return context.Error(global::app.error.@this.FromException(ex));
}
```
