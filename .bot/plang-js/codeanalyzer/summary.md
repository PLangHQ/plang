# codeanalyzer, plang-js

**Version:** v11

**What this is:** review of plang.js stage 3a (an answer steers the page: `element`, `event`, `navigate`, `call`, before/after).

**What was done:** v10 failed it on two silent failures. v11 judged the coder's fixes (`5926263ef0`): FAIL, next coder. v10's 2 to 6 are fixed. Left: (1) a real click or Enter on a submit button still wipes the error of a click event on the form or `body`; (2) an error whose asker is `<body>` is placed outside it and never cleared. Details and what a fix must keep: `v11/report.md`.

**Code example:** `Page.Click` in the tests is `el.click()`, which orders events unlike a person's click. Behaviour between a click and its submit needs `Input.dispatchMouseEvent` / `Input.dispatchKeyEvent`.
