# codeanalyzer: encryption

**Version:** v14, decision 64 and follow-ups on `encryption-shape` (cbfb44c10..3f7af5bb1). **Verdict: PASS**, `encryption-shape` goes into `encryption`.

## What this is
What the app closes with its own key is signed over the form it reads back in; somebody else's signature that isn't over that form stops the encrypting.

## What was done
Review only: `v14/report.md`. v13's points are built (`View.Keeps`, `IsAbout`, the action reader's test).

**Open, to fix on `encryption`:** a plain number signed by another app is refused by every encrypt, and once a step has read it, a plain `.plang` save of it can't be read back. Older than these commits; cause not pinned down.

## Code example
```csharp
// View.cs: one place says whether plang keeps what a view writes
case "properties" when (typeRef?.View ?? reader.View).Keeps:
```
