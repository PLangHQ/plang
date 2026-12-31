# auditor, plang-js

**Version:** v8 (matches the coder's). **Verdict: FAIL** on `eeace9131`; next is the coder.

**What this is:** the audit of plang.js stage 2a, the browser side that sends a page's links and forms as signed Data and
shows what comes back (`js/plang`, against a stand-in server in the tests).

**What was done:** read the js whole, checked the seams with C#, probed in Chromium (temporary tests, removed), ran the
145 plang.js tests (141 green, 4 skipped, 0 red). Details: `v8/report.md`.

**To fix:** a form's input names overwrite the DOM members plang.js calls (`matches`: sent unsigned by the browser;
`after`: error lost; `id`: appended form doubled); security's `data:` address finding; two untested guards.
**For the architect:** a server's goal call with no inputs is a POST.

**Code example** (the problem):

```ts
this.node.matches('[rel~="external" i]')              // form with <input name="matches">: not a function
Element.prototype.matches.call(this.node, '…')        // what the node itself can't overwrite
```

**Before:** v2 failed stage 1, v3 passed it.
