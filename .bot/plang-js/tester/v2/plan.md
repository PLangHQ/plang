# tester v2: plang-js stage 1

Written at the end of the session, not before it.

1. Gate: `d247e357f` has a `./dev.sh full` from the coder; HEAD `c5449929f` differs only in `.bot/`. Not re-run (CLAUDE.md, "one full test run per commit").
2. Run the `PLang.Tests.Js` tests here (another container, Chromium under `/usr/local/pw-browsers`), then repeat them.
3. Deletion test: mutate the built `js/plang` under the test binary (no source edit), restore.
4. Probe browser/plang agreement with a temporary test, removed afterwards.
5. Coverage of the changed C# files.
