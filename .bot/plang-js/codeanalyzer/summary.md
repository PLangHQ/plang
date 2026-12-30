# codeanalyzer, plang-js

**Version:** v1. **Verdict: FAIL** on `81280d25d`; next is the coder.

**What this is:** review of plang.js stage 1, the browser side that reads, writes and signs a Data in plang's format
(`js/plang`, `plang.js.targets`, two number kinds, a cdp fix).

**What was done:** read the whole diff against the C# it mirrors; confirmed four bugs by running them (throwaway probes,
removed). Details and fixes: `v1/report.md`.

1. A null property is read as a dict (`property/list` uses the dict entry rule; C# doesn't).
2. An IndexedDB open over 3 s makes a new key, so a new identity. Needs a decision.
3. `Store.add` overwrites in memory.
4. A deleted source leaves its built `.js`.

Then: `Null.create` passes values through, `Error` is changed after it is made, two names, one older line in `cdp`.

**Still owed:** the bench (load was 60+).

**Code example** (finding 1):

```ts
list.#property.set(name.toLowerCase(), Entry.read(reader, name));   // now: the dict rule
// a property is a whole record: the data reader reads it; a bare null is not there
if (!reader.null()) list.#property.set(name.toLowerCase(), new DataReader().read(reader, name));
```
