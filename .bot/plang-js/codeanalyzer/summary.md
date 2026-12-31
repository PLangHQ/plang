# codeanalyzer, plang-js

**Version:** v13

**What this is:** review of plang.js stage 3a (an answer steers the page: `element`, `event`, `navigate`, `call`, before/after).

**What was done:** v10 and v11 failed it on errors that vanished or never left the screen; v12 passed the fixes. The tester then found guards that could be removed with all tests green. v13 judged the coder's answer (`f654c2779d`, seven tests and a rename): PASS, next tester. Each test went red on its own break. Details: `v13/report.md`.

**Open for the architect:** security v4 finding 4 (a server's `before click` that calls a goal does not stop a submit button, and the page's own guard after it never runs); the lists in coder `v12` to `v14` `result.md`.

**Code example:** a guard is pinned by what it must keep from happening, not only by the error shown.

```cs
await Assert.That(await page.Text(Errors)).Contains(expected);
await Assert.That(site.Requests.Count(r => r.Path == "/order")).IsEqualTo(when == "after" ? 1 : 0);
```
