# codeanalyzer: webserver

**Version:** v12. **Verdict: FAIL. Next: coder** (nothing for the builder). Judged 4daf2a6e1.

**What this is:** stage 4 of webserver, files: `route.static`, one place that sends a file, events on a file's address.
v10 failed it, v11 passed, security then found F19 (a guard passed by another spelling of a name) and e262f45ec fixes it
by sending a static file only when the address spells each name as the disk does.

**Done:** v12 judged that fix. It refuses the other spellings, but (1) on a case-blind disk mounted on Linux another case
is now a 404, since the folder is listed by a pattern Linux matches as written, and `SpellingTests`' fake disk ignores
case; (2) a name with no ASCII letter lists its folder even when nothing is there (`/big/é` among 20,000 files: 25 MB,
59 ms).

**Example of the fix for (1):**

```csharp
// pattern for the listing: any letter, then the exact compare that is there
var pattern = string.Concat(name.Select(c => char.IsAsciiLetter(c) ? '?' : c));
```

**Left:** details in `v12/report.md`. Small: a failed listing is a silent 404; `answer.Cut`; two `Send`s on `request`.
