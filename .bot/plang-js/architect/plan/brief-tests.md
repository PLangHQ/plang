# Brief: test designer, plang.js stage 1

Read, in order: `../plan.md`, `../stage-1-data.md`, `test-strategy.md`, `test-coverage.md`. `../summary.md` holds Ingi's words behind each decision number.

**Do:** write the tests for stage 1, red today, at the path of what they test, the plan's under `test/plan/plang-js/`. Production code is not yours.

**Known to be hard, find out early and tell me:**
- plang's browser goals name a Chromium at `/usr/lib/chromium/chromium`, which the bots' containers don't have; one is at `/usr/local/pw-browsers` (`.bot/architect/backlog.md`, the window and browser entry). The `browser` module has no plang tests yet.
- There is no web server yet. Chromium blocks ES module imports from `file://`; say how the built modules get into the page.
- `tsc` is not in the repo or the container. It comes from the npm registry as a tarball (`@typescript/typescript-linux-x64`, a native program in `package/lib/tsc`), fetched over https, without npm.

**Leave:** later stages; plang's signature itself (its own branch).

**Throwaway apps** go in `/workspace/plang/scratch/`; stand outside a folder when deleting it.

**Send me** (`ph-architect-plang-js`): what you wrote, what is red and why, what waits on the signature branch, and anything in the plan that didn't hold.
