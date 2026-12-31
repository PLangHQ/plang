# webserver, codeanalyzer

**Version:** v10, stage 4: files (0b8ccae2e..07f65271f). **Verdict: FAIL. Next: coder** (builder's part is fine).
Details in `v10/report.md`.

**What this is.** Plang serves the app's files (`add static route`), a goal can guard them, and `write out file` sends
one through the same place.

**What was done.** Read the stage's files, probed the never-sent rule (probe removed), benched birth, request and held
memory with rests, and the merge commit apart from the stage.

**Open for the coder.** (1) `a:b.goal` / `x:y.pr` are served. (2) The request's time needs its own type with a
disposable hold. (3) Two kinds of file in place of `_cache == null` / `isTimed`. (4) One birth for "a file ready to
send".

**Open for the architect.** Root birth and request are about 110 KB up from the runtime2 merge; the stage adds 14 KB to
a root request. The channel's `is file` and the two "is it xml" answers need the locked core.

**Example**

```csharp
// route/static IsSent: ':' is a character of a name on Linux, so judging only what stands before it misses a:b.goal
var plain = name.Split(':')[0].TrimEnd('.', ' ');
```
