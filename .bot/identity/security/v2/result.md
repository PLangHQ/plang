# identity — security v2 (identity-folder a4c0d3ef1, with 200 at 8f3bd366a)

**Verdict: PASS**, for `identity` with `identity-folder` a4c0d3ef1 merged in. `identity` alone does not hold 199 or 201.

## v1's findings

1. **The clock (High): fixed**, 8f3bd366a. Ran: every v1 clock probe answers PermissionDenied, held and stored, set in the run's, the actor's and the system actor's memory, as a datetime and as a text. No read of `%NowUtc%`, `%Now%` or `%GUID%` is left in `PLang/app`.
2. **The private key handed over (Low): fixed**, e37b6a433 (201). The holder gets the public key alone. Ran `PermissionRequestTests`, whose pin reads what the holder's handler was handed.
3. **Control characters on a terminal (Low): accepted**, in the backlog.
4. **A `"` in a name (Low): fixed**, e37b6a433. Ran `HandlePermissionDeniedTests` (39): a `"` or an unseen character in the path or in the app's folder asks nobody.

## 199's question (ran, the real goal)

A file or a folder named like a variable (`%folder%`, `%path%`, `%identity%`, `%answer%`, `%!app.filesystem.root%`) is shown as written, never expanded. The path comes first, the folder last, each in quotes.

Also ran: `PermissionCheckTests` (54). The full gate is the coder's (no new red), not run by me.

## Known, not findings
- A long run of spaces in a path pushes the rest of the question away; its true start still shows.
- Names that only look blank are asked about (198).
- fca6ce942 (the build's own check) is outside this review.
