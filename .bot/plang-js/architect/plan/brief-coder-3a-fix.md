# Brief: coder, plang.js stage 3a, after five rounds

Read `.bot/plang-js/tester/v15/result.md` and `../../security-report.json` (4 to 7), `.bot/plang-js/auditor/v14/report.md` (A2, A3).

## Do, each with a test seen red first
1. **Tester v15, 1 to 4:** tests only. `tester/v15/probes.cs.txt` can go into `LateTests`.
2. **Security 4** (decided): when a click has a `before` that may wait and the browser would act by itself, plang.js takes the browser's action back at once, and does it itself after every `before` has passed (a submit button: `form.requestSubmit(submitter)`). One that returns false, or fails, stops it. The same for a checkbox and a link that stays the browser's.
3. **Security 5** (decided): a binding the server sends that is already there (same element, moment, `when` and actions) isn't added again. A page's own `before`/`after` in JavaScript are its own and are all kept.
4. **A2** (decided): an event the server bound goes with the page that brought it, on `body` and `html` too.
5. **Security 7:** an `element` or `event` line of a navigation answer that is past doesn't land.

Security 6 is accepted (the app's own server). A3 is a limit of this stage: say it in your report.

## Gate
`./dev.sh full` on the last commit, counts and reds by name.

## For the reviewers
Judge this round's change. **Tester: at most 8 mutations**, on what comes from outside, signing and what stops a send; a step that runs long says why.
