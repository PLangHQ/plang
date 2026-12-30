# v2 codeanalyzer: plang.js stage 1, round 1 fixes

Judged `29ebe8126` (code: `d247e357f`) against `81280d25d`. **Verdict: CLEAN (PASS). Next: tester.**

Patterns (`obp-patterns.md`): 1 (saved and read back), 6 (whole at birth), 11 (first asker loads). The round follows them.

## v1's findings
All eight are fixed, and so are the depth, `data.signature` and test-helper nits and the test gaps.

**Seen red:** with `js/plang` and `plang.js.targets` put back to `81280d25d` (restored after), 10 of the new browser
tests fail: Read 2, Key 4, Signing 2, Write 1, Build 1. On `HEAD`: Read 29, Key 24, Signing 15, Write 24, Build 3,
Refusal 12, CdpEvent 2, none failed. The cdp test was not run against the old line; by reading it can't pass there,
since that line threw `InvalidOperationException`. I didn't repeat the full run (the coder's on `d247e357f` is the gate).

## For the architect to decide
**The store, option (a)** (`js/plang/app/store/this.ts`). It does what v1 recommended: a silent or failing database
fails the signing and the identity stays stable. One case to weigh that the coder's note leaves out: it counts a
browser as refusing only when `open` **throws**. Some refuse through `onerror` instead (Firefox private windows before
115, from memory, not checked here). Those now can't sign at all; before, they signed with a key in memory.

## Not blocking
1. **The two new catch filters have no test** (`browser/this.cs:122`, `headless/this.cs:217`). By reading, deleting
   `AppException or` fails nothing; at `:122` that would leave Chromium running when `browser.stop` meets a dead pipe.
   The code is right as it stands.
2. `browser/screen/this.cs:317`: `Tab`'s filter no longer catches what `Ask` throws on a refused pipe. The event queue's
   catch-all takes it, so nothing changes. Adding `AppException` keeps the three filters alike.
3. `store/this.ts:57`: every ask starts a 3 s timer that is never cleared and builds an `Error` when it fires, also
   after the database has opened. Harmless at the few asks a page makes.

## Older, in files the round touched by one line (backlog)
`browser/this.cs:62` `Started` answers a tuple, not Data; `headless/this.cs:108` builds its frame's json by hand.
Neither is small.

## Shape smells (round 1 diff)
glued name, creative name, naked collection (`Error.list` is now readonly), middleman, cross-file lock, stored twice,
split lifecycle, flat copy, raw hand-off, broken seal, opened box, clr leak, late stamp, envelope, eager placement,
second answer, verb+noun: **no**. Stray helper: nit (`Entry.#hasName`, older). Fork: the store's database-or-memory and
`Identity`'s two forms, both as in v1.

## Per file
CLEAN: `store`, `property/list`, `data`, `error`, `null`, `type/list`, `json/writer`, `signature`, `serializer/json`,
`plang.js.targets`, `cdp/this.cs`, `browser/this.cs`, `headless/this.cs` (notes above).

## Locked core
No non-private C# member added.

## Bench
**Not run, still owed.** planghost's load was 55 to 84 all review; a row would say nothing. The part the diff touches is
`build` (`BENCH_SKIP="birth request sweep ptest"`).

## Open
- Store (a): confirm, with the `onerror` case above.
- The brief's item 4 (a large number written as text) is unbuilt: it waits for a yes on one line of the pinned surface
  (`coder/v1/result.md`). Stage 1 isn't complete without it, or without a decision to move it.
