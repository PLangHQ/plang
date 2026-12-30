# Test strategy, stage 1

**Scope:** what `../stage-1-data.md` builds, nothing of later stages. The coverage in `test-coverage.md` is the contract.

**Layers:** there is no other JavaScript runtime (34), so every test of plang.js runs in Chromium, driven by plang's own `browser` module, from plang tests under `test/`. The build step (`tsc` pinned and checked) is tested in C# or plang, whichever reaches it.

**Cuts:**
1. **plang writes, the browser reads.** plang writes a Data (nested dict and list, numbers, a signature) in its own format; plang.js reads it and every value and type is what plang had.
2. **The browser writes, plang reads.** plang.js writes a Data; plang reads it back to the same values.
3. **A signed Data, in the browser.** Signed with each kind of key, its signature holds over the bytes as written, and fails when a byte changes.

**Not covered:** plang accepting the browser's signature (waits on the signature branch: write those tests, marked as waiting); anything on a page.
