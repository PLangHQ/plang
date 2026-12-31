# codeanalyzer, plang-js

**Version:** v10. **Verdict: FAIL** on `07f205a904` (code `86bb49ba7f`, stage 3a); next is the coder.

**What this is:** review of plang.js stage 3a: an answer steers the page (`element`, `event`, `navigate`, `call`), and a
page's own code runs before and after what plang.js does.

**What was done:** two silent failures, both seen in Chromium: (1) a server event's run calls `element.clear()`, so an
`after` event wipes the request's error, or a failed `before`'s; (2) a late `navigate` moves the address while another
page is shown. One minor (reading an entry written three times) and three nits. Details and questions for the
architect: `v10/report.md`. The sweep's time (145.7 s against 130.0) is unexplained on the branch; not re-measured (load).

**Code example:**

```ts
// type/item/event/this.ts: each run says the person asked, so the second run of one click removes the first's error
element.clear();
const answer = new Answer(new Goal(location.href, element.app), element);
```

**Before:** v1 failed stage 1, v2 passed it, v3 to v6 failed stage 2a, v7 passed it, v8 failed the round after the
auditor, v9 passed it.
