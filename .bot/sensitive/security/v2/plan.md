# security v2: the full pass on `sensitive` (code d105caf2c, head 532fefb05)

Reviewed against runtime2 d200c5ae4, the branch's parent. Probes are plang apps with made-up secrets in the scratchpad,
run on the built binary, against a local request logger. No production edits.

1. Build. Make a runtime2 binary beside it (worktree) so each finding can say whether runtime2 has it.
2. v1's tables again (`result.md`, `sign-ruling.md`, `leak.md`).
3. Sinks not reached: callback, tool arguments, snapshot, template file, llm message.
4. Stored secret into each sink; signed message and relay; views; verify and mask digests; built text; sign.
5. 45's six directions; 77/81/83 redirects, both clients.
6. View.Option (setting's environment and headers), `look.IsPlain`, one send's view (same secret named and nested),
   dict-as-list options that grant.
7. Errors, debug, snapshot, test report, llm cache, crash.

Output: `result.md`, `verdict.json`, `../../security-report.json`, sent to the architect before the coder.
