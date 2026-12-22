# v95 — 189 + 191 (5520de2d3, cc2d45236) and where the bisects stand

Verdict: **FAIL (coder), small.** The goal gives nothing wider than the user said y to; two refusals have no pin.

Question: is there any answer, from the user or the llm, that gives more than the user said y to? **No.** Read through the shipped goal: a permission is born only at the last step, after a `y` (case ignored, whole answer) to "Allow it for %time%?", and the length shown is the same `%time%` the give reads. Paths:
- `n`, `no` in words (llm 'no'), a refusal holding a length (llm 10m, user shown it, says n): refused (pinned: `No_Refuses…`, `NoInWords_…`, `ARefusalHoldingALength_ShownAndRefused…`).
- No second answer (EOF): ChannelEof 400, nothing given (pinned).
- A length the llm can't give ("about a week"): DurationParseFailed, nothing given (pinned).
- "1h 5d"-style sums: the short parser sums every capture, the user is shown the same text. Consistent.

## Findings
1. **Unpinned: a second answer that is not y** (`yes`, `maybe`, `ok`, empty). The step is `if %sure% is not 'y'`; the tests type only `y`, `n` or nothing as the second answer. `is not 'y'` → `is 'n'` (only n refuses) leaves all eight tests green, and that form would give on "maybe". Add `ARefusal…` with a second answer `maybe`/`yes`, nothing given. (Deletion by test enumeration; I did not edit the `.pr`: the hook forbids any edit of a `.pr`, a mutation included.)
2. **Unpinned: a failing llm gives nothing** (no key, HTTP 500, empty body). Every stub answers; none errors. By reading, the failed step ends the goal and `%time%` is unset (an unset `%var%` fails, 188), but nothing pins it. Add one test: the llm errors → the request fails, nothing given.
3. **Nit, observed by probe:** an absurd length (`99999999d`, `36500000d` = 100,000 years) makes `duration.Resolve` throw `OverflowException` (TimeSpan overflow in `short`'s `Unit`), not DurationParseFailed. It gives nothing (the user has not got there with a y; the throw is before the give), but it is a plain .NET exception on a user's own input, and which catch turns it into an error was not traced. `short`'s `Read` should answer null (or the parse error) when the span overflows. `36500d` (100 years) reads fine.

## Bisects
- **Root birth**: f4c70e19a^ 2231 KB, f4c70e19a 2211 (fix: −20 KB), f70c7cbaf 2226 (+15 after). The coder's fix works; ~+15 came back between f4c70e19a and f70c7cbaf (3803ae91e, db6e3024f, 73c2a24bf, f70c7cbaf), each of 4 commits unmeasured one by one; birth 2197 on the parent, band ±25: now +29, was +54 before the fix. Not bisected further (single run each; bytes are stable with PGO off).
- **Root request ~+95 KB**: a9c664818 3934 → fcd86af8f^ 3922, fcd86af8f 3937, e8f538fd6 3920, **c315cfe15 4021 (+101)**; its sub app 248 → 241. c315cfe15 is the os `PermissionDenied` event binding `permission.check.on.error` (decision 176): the same one-time event cost as 190 (read and bind), so the +95 is 190's. The other ~+60 (4021 → 4082 at 25ce90007 and unchanged after) sits in c315cfe15..25ce90007: the 178 round (218e0ac01, the read's own settings layer; my 178 bench measured +45, in band). 17097d797 4081, e0ebe2342 4081, f70c7cbaf 4081: nothing after adds to it.
