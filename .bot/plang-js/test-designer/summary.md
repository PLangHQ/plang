# test-designer, plang-js

**Version:** v1

**What this is:** the tests for stage 1 of plang.js (the Data in the browser): reading and writing plang's wire, the user's key, signing, the refusals and the `tsc` build step. Nothing of plang.js exists yet.

**What was done** (`PLang.Tests/Wire/js/plang/`, C# as the architect chose; plang tests come with stage 2):
- `Page.cs`: serves `js/plang/` from beside the test binary on 127.0.0.1, starts the Chromium it finds (`/usr/lib/chromium/chromium`, else `/usr/local/pw-browsers`; fails, never skips) with plang's `terminal.open` and speaks to it with plang's `cdp`. **`Page.Contract` is every plang.js name the tests stand on**: change names there.
- `Wire.cs`: what plang writes and reads, and real Ed25519 for the tests that need it.
- `ReadTests`, `WriteTests`, `KeyTests`, `SigningTests`, `RefusalTests`, `BuildTests`.
- The build target the tests drive is `BuildPlangJs` with property `TscHash` (`plang.js.targets`).

**State (machine pl-plang-js):** 57 tests: 53 fail, 4 skipped (waiting on the signature branch: plang accepts the browser's signature, and refuses a changed byte, with each key).

**Blocker, production, the coder's first fix:** `PLang/app/module/browser/type/cdp/this.cs:87` makes a Data with no context, so every DevTools request throws "a Data is born with its context". `browser.start` is broken by it too. Today 51 of the 53 reds are this one. With the line patched locally (then reverted) and empty stand-in modules, the harness loaded the page and the tests failed on the missing plang.js.

**Also known:**
- Bot containers run as root, so Chromium needs `--no-sandbox`. The harness adds it; `os/system/browser/Headless.goal` doesn't, so a link to Chromium alone won't make `browser.start` run here (stage 2).
- The signing test expects `sha256` for the browser's hash (no keccak in a browser, and no library), over the inner record's bytes as written.
- P-384's signature name isn't settled: the test asks only that it contains `384`.

**Code example** (a test reads as this):
```csharp
var wire = await data.Written(global::app.View.Out);                    // plang writes
var said = await page.Text("return String(await plang.read(a0).value())", wire);  // the page reads
```
