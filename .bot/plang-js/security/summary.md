# security, plang-js

**Version:** v1. **Verdict: PASS** on `8b926a624`; next is the auditor.

**What this is:** review of plang.js stage 1: the browser side that reads, writes and signs a Data in plang's format (`js/plang`, `plang.js.targets`, two number kinds, a cdp fix).

**What was done:** read the whole of `js/plang`, the build and the C# diff; checked the compiler's pinned hashes against npm. No critical, high or medium finding. Details: `v1/result.md`, `../security-report.json`. Tests were not run.

**Open (low, for stages 2 and 3):** a received signature is unchecked and unmarked; a signed Data that changes is still sent as signed.

**Code example** (what finding 2 rests on):

```ts
// encode: a held signature writes the record it kept, not the Data as it is now
if (data.signature) await data.signature.output(writer);
else await data.output(writer, true);
```
