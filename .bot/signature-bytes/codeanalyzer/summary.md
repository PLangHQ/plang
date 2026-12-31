# codeanalyzer: signature-bytes

**Version:** v1, the first piece (0f86c3973..ab5c38ab5). **Verdict: PASS.**

## What this is
A `variable` names a variable of whoever reads it. One a stranger sends could make the program hold, send or show its own `%password%`.

## What was done
Review only: `v1/report.md`. The rule holds; taken out, five of Eve's rows go red. Four small items: two comments, one untested error arm, one pair of parentheses.

## Code example
```csharp
if (reader.Source is not { IsBuilt: false } source) return Resolve(...);  // ours
if (source is wire) throw new DeclinedException(...);                     // being opened
return new wire.text(...);                                                // left unread
```
