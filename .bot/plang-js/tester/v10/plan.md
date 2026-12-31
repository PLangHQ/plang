# tester v10 plan: coder's v9 and v10 (A1-A5, runtime2's wire, v10's one answer)

1. Build; run the plang.js tests, repeated.
2. Full gate not run again (coder's, on b4d32e67c, same code). Check no code moved since.
3. Break the built .js where a silent failure would hurt: the send guards, the prototype reads, the escaping, the signature layer.
4. Probe survivors against the real build. Report.
