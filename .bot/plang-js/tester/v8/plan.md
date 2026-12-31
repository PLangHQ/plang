# tester v8: plang.js stage 2a

1. No full rerun: only `Tools/Bench/record.md` changed since the coder's gate on `e730b8d13`.
2. The plang.js tests in a loop, for flakiness.
3. Break the built `.js` where a silent failure would hurt, with a canary.
4. Probe what survives, to tell a test hole from a bug.
