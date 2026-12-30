# codeanalyzer, plang-js

**Version:** v2. **Verdict: PASS** on `29ebe8126`; next is the tester.

**What this is:** review of plang.js stage 1, the browser side that reads, writes and signs a Data in plang's format
(`js/plang`, `plang.js.targets`, two number kinds, a cdp fix).

**What was done:** v1 failed it on four behaviours (null property, a new key on a slow database, `Store.add`
overwriting, stale build output) and four small ones. v2 checked the coder's fixes: all hold, and 10 of the new tests
fail on the old code. Details: `v2/report.md`.

**Open, for the architect:** confirm the store's option (a); the brief's item 4 (large numbers as text) is unbuilt and
waits for a yes on the pinned surface. **Still owed:** the bench's `build` part (load was 55+).

**Code example** (the pattern of the v1 fix):

```ts
// a property is a whole record: the data reader reads it; a bare null is not there
if (!reader.null()) list.#property.set(name.toLowerCase(), property.read(reader, name));
```
