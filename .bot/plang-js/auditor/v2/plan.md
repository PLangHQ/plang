# auditor v2: plan (tester has now run; replaces the blocked plan)

1. Read coder, codeanalyzer, security, tester outputs.
2. Trace across the seams: plang.js <-> C# wire format (read/write/sign), build target <-> publish/consumers,
   the two number kinds and the cdp fix <-> their callers, locked-core surface.
3. Run what the prior bots could not tell apart; no full sweep again on the same commit (CLAUDE.md).
4. Report, verdict.json.
