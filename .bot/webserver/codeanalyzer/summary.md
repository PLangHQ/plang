# codeanalyzer: webserver

**Version:** v13. **Verdict: PASS. Next: tester.** Judged 8ec9cfebe (code: 0e0b9a8b1).

**What this is:** stage 4 of webserver, files: `route.static`, one place that sends a file, events on a file's address.
v10 failed it, v11 passed, security found F19 (a guard passed by another spelling of a name), v12 failed the F19 fix
(another case 404'd on a case-blind disk, and a request for nothing listed a folder).

**Done:** all of v12 is closed. The listing's pattern was checked against 36,053 real names, the coder's test was seen red
with the old pattern, and held memory after 15,000 file requests is flat.

**The fix's shape:**

```csharp
// wider than the name; the exact compare after it decides
var pattern = string.Concat(name.Select(c => char.IsAsciiLetter(c) ? '?' : char.IsAscii(c) ? c : '*'));
```

**Left:** small list in `v13/report.md` (a waiting question in `Unlisted`, unreachable; `at` as an index; `answer.Cut`;
two `Send`s). For the architect: a letterless file name lists its folder at each request (a disk member would end it).
