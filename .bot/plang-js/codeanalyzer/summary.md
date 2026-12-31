# codeanalyzer, plang-js

**Version:** v3. **Verdict: FAIL** on `d067359e8` (stage 2a); next is the coder.

**What this is:** review of plang.js stage 2a, the browser side that sends a page's links and forms as signed Data and
shows what comes back (`js/plang`, against a stand-in server in the tests).

**What was done:** the stage's tests are green, but probes in Chromium found seven behaviours that fail:
`href="#"` replaces the page; one bad selector binding breaks every form; a script after an external script runs
first; a goal call in an answer wipes the error before it; a `form=` file input is sent as `""`; a link with `*` is
refused; an input named `__proto__` is dropped. Eight guards can be removed with every test green. Six small OBP and
simplification items. Details: `v3/report.md`; bench (no finding): `v3/bench.md`.

**Open, for the architect:** parts into one `plang-target` can land out of order; a page answer's `<body>` attributes
are dropped; the `before` rule and `on.click` the coder raised.

**Code example** (the pattern of finding 1):

```ts
// '#' has an empty hash, so url.hash can't say the address names a section
get #isSection() { return this.node.href.includes('#') && this.app.goal.get(this.#address).isCurrent; }
```

(`area` and SVG `a` need the attribute, not `.href`; the coder's to shape.)

**Before:** v1 failed stage 1 on four behaviours, v2 passed it (`v2/report.md`).
