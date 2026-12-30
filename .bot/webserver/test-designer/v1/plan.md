# webserver stage 2, tests: plan

From `.bot/webserver/architect/plan/brief-tests-2.md`. Written after the work had started, not before it.

1. One plang test for each row under `Answers` in `test/plan/webserver/start.goal`, in words; the index changed as the brief says. No `.pr`.
2. One C# test for each of the 48 rows. Real where the API exists today (44, 46, 47, 48), a contract stub where the server's types don't.
3. See the real ones red for their reason; commit, push, report.

No batch approvals: the brief was sent by the architect to be carried out whole.
