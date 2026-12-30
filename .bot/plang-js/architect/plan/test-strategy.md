# Test strategy, stage 1

**Scope:** what `../stage-1-data.md` builds, nothing of later stages. The coverage in `test-coverage.md` is the contract.

**Layers:** there is no other JavaScript runtime (34), so every test of plang.js runs in Chromium. In stage 1 they are C# tests that serve the built js on 127.0.0.1 and ask the page through plang's browser classes; plang tests come with stage 2. The build step (`tsc` pinned and checked) is driven through its MSBuild target.

**Cuts:**
1. **plang writes, the browser reads.** plang writes a Data (nested dict and list, numbers, a signature) in its own format; plang.js reads it and every value and type is what plang had.
2. **The browser writes, plang reads.** plang.js writes a Data; plang reads it back to the same values.
3. **A signed Data, in the browser.** Signed with each kind of key, its signature holds over the bytes as written, and fails when a byte changes.

**Not covered:** plang accepting the browser's signature (waits on the signature branch: write those tests, marked as waiting); anything on a page.
