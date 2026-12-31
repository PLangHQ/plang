# webserver, codeanalyzer

**Version:** v9, stage 2 run 2, the fix after v8 (to f7459d58c). **Verdict: PASS.** Next: security.
Details in `v9/report.md`; v6 to v8 cover the rest of the run from 918a8baab.

**What this is.** Plang answers on the web: what a visitor sends, the answer's status, headers, cookies and redirect,
what a visitor is told of an error, and goals before and after a request.

**What was done.** Checked that v8's two findings are closed, mutated the visitor's catch (reverted), ran the
webserver tests, benched birth and request (unchanged).

**Open (architect).** The decisions row on run 2's bytes.

**Example**

```csharp
// after the catches of what a visitor can get wrong: a read never faults, so End can wait for it
catch (System.Exception ex) when (ex is not (System.OutOfMemoryException or System.StackOverflowException))
{
    return context.Error(global::app.error.@this.FromException(ex));
}
```
