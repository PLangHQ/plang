# codeanalyzer, plang-js

**Version:** v12

**What this is:** review of plang.js stage 3a (an answer steers the page: `element`, `event`, `navigate`, `call`, before/after).

**What was done:** v10 and v11 failed it on errors that vanished or never left the screen. v12 judged the fixes (`cfec287e11`): PASS, next tester. New tests red on the old scripts. Left: one naming nit (the `before` parameter is a list of errors, and shadows the DOM `before`), for the coder's next commit. Details: `v12/report.md`.

**Code example:** `Page.Click` in the tests is `el.click()`, which orders events unlike a person's click. Behaviour between a click and its submit needs `Page.Press` / `Page.Enter` (real input).
