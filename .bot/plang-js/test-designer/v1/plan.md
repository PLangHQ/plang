# plang.js stage 1 tests: plan

Brief: `../../architect/plan/brief-tests.md`. Coverage contract: `../../architect/plan/test-coverage.md`.

**Status: written.** The architect chose C#, a root `plang.js.targets` with output `$(OutDir)js/plang/`, and the Chromium that is there. See `../summary.md`.

## Found before writing (Chromium 159 from /usr/local/pw-browsers)

- Headless `browser.start` can't hear the page: only `on frame` is taken, `on message` is silently ignored; `plang()` is bound by the screen browser only, `window.call` is screen-only.
- `file://`: importing a module is blocked (CORS) without `--allow-file-access-from-files`. `crypto.subtle` (Ed25519, P-384) and IndexedDB work.
- `os/system/browser/Headless.goal` names `/usr/lib/chromium/chromium`, absent in bot containers.
- `tsc` 7.1.2: `@typescript/typescript-linux-x64` over https, sha512 matches the registry's, `package/lib/tsc` runs without Node.

## Proposed

C# (TUnit) for stage 1: the test serves the built js and a test page on 127.0.0.1, starts Chromium through plang's browser classes and asks the page over DevTools. No production change to the browser module. Stage 1 shows the developer nothing; plang tests come with stage 2's web server. This differs from decision 34, so it waits for the architect.

## Areas (from test-coverage.md)

| Area | Tests, about |
|---|---|
| plang writes, browser reads (each type, property, properties skipped, signature layer, lazy value, large number) | 10 |
| browser writes, plang reads | 4 |
| context and app | 1 |
| key: first need, survives reload, Ed25519 / P-384, not extractable | 4 |
| signing: holds over bytes, non-ASCII and `+ < > & '`, changed byte | 3 |
| refusals: unknown type, unknown @schema, no type, not the format | 4 |
| build: tsc hash mismatch | 1 |
| waiting on the signature branch: plang accepts the browser's signature (each key kind) | 2 |
