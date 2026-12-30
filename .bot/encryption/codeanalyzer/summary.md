# codeanalyzer: encryption

**Version:** v6, stage 3 (for a friend). **Verdict: PASS**, tester next.

## What this is
`encrypt %x% for %key%` with a friend's public half (X-Wing), and a message that opens by itself when the one who sent it wrote it.

## What was done
Review only: `v6/report.md`. Stages 1 and 2a are closed. To tidy, none blocking:
1. Before the password: each part reads its own fields, so the reader holds no list of them.
2. The key's `Closed` is the body of `Encrypt` under the name of the value's bytes.
3. `encrypt` for the app asks for the crypto setting twice (456 B of a 1.25 KB growth).

The root app's +35 KB is the class count (an empty class costs the same), not stage 3.

## Code example
```csharp
// today, data/schema/encryption.cs: the reader knows both sets of fields
if (part == Secret.Word && field.Count == 2 && …) value = new Secret(…);
else if (part == XWing.Word && field.Count == 3 && …) value = new XWing(…);
```
