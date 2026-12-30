# tester v33 plan

Judge HEAD 32ff7ef7c (code 9eab2335b).
1. Read the diff since v32: one production change (`build.setup.Top`) and the new tests.
2. Break each line v32 named again (findings 1 to 8) and see the new test go red. Same for `Top`.
3. Run the db classes repeatedly (the two rewritten timing tests, under load).
4. No full suite: the coder's gate on 9eab2335b is this commit's run (CLAUDE.md, "One full test run per commit").
