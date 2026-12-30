# Brief: coder, plang.js stage 1

Read, in order: `../plan.md`, `../stage-1-data.md`, `test-coverage.md`, `.bot/plang-js/test-designer/v1/plan.md`. `../summary.md` holds Ingi's words behind each decision number. Then the tests, `PLang.Tests/Wire/js/plang/`: 57, 53 red, 4 waiting on the signature branch (leave those skipped).

## Do
1. **Fix first:** `PLang/app/module/browser/type/cdp/this.cs:87` makes a Data with no context, so every DevTools request throws. Give it the pipe's app's System context. 51 of the reds are this.
2. **The build:** root `plang.js.targets`, target `BuildPlangJs`, property `TscHash`, as `stage-1-data.md` says. The compiler is `@typescript/typescript-linux-x64` from the npm registry over https, without npm; version and a hash for each platform plang builds on are pinned in the file.
3. **plang.js:** what stage 1 lists, in `js/plang/`, until the tests are green.
4. **Large numbers** (decision 27): plang's own format writes a number that JavaScript can't hold exactly as text, and reads it back. It is the number's own look in that writer (`Write(plang.Writer)`), with a C# test. Change no public or virtual surface; if you must, stop and ask.

## OBP and names
- `Documentation/v0.2/obp-patterns.md` and `obp-smells.md` hold for TypeScript too. A type is one folder that reads, writes and shows itself; no switch on a type or a `@schema` that a member could answer; the first asker loads; nothing prepared at start.
- The names in `Page.Contract` are the test designer's. **C# wins:** read the member in `PLang/app` first, and where C# names it otherwise, use C#'s and change `Page.Contract`. Known: in C# the identity signs (`app.actor.user.identity.sign(data)`), not the actor. A text is not got by `toString()`.
- TypeScript strict. No external library, no other JavaScript runtime, nothing built committed.

## Settled for this stage
- The signature's hash is sha256 over the value's bytes as written.
- The P-384 signature's name is `p384`; Ed25519's stays `ed25519`. plang learns `p384` on the signature branch, not here.
- The signature's layout stays inside the `signature` type.

## Gate
`./dev.sh full` on the last commit, with its counts and its reds by name. No `.pr` is hand-edited. Stand outside a folder when deleting it; throwaway apps in `/workspace/plang/scratch/`, gone before the full run.

## Report
What you built and where; which names differ from `Page.Contract` and why; what is red and why; anything in the plan that didn't hold.

## After round 1 (architect, 2026-12-30)
- **A silent or failing browser database:** (a) stays, the signing fails with `StoreUnavailable`. A user's identity is never swapped without a word. (b) and (c) are not built.
- **Large numbers (item 4):** moved to stage 3, where the server first sends to a page. Don't build it now; no surface re-pin in stage 1.
- **This run** is for the tester and the auditor. Build only what one of them sends back.
