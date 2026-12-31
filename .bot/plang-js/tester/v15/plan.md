# tester v15: plang.js stage 3a, the auditor's A1 fix

Scope: `ea95049e34..HEAD` (coder v15, `c9fcfa9314`): 4 ts files and `LateTests` (8).

1. The coder's full gate on `c9fcfa9314` stands (only docs and `.bot` since). Not re-run.
2. Build, run `PLang.Tests.Js`; repeat `LateTests` under load.
3. Break each new guard on the built js, and the claims of `result.md` the tests may not pin.
