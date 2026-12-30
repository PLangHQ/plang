# codeanalyzer: encryption

**Version:** v8, stage 4 mended. **Verdict: PASS**, tester next.

## What this is
`encrypt %x% with password %pw%` (Argon2id), and the fixes to the v7 review.

## What was done
Review only: `v8/report.md`. Stage 4's two findings are mended and every earlier stage is closed. Left, not blocking: an asker with the lower `parallel` can wait for ever under a steady stream of askers with a higher one; `encrypt` with no algorithm asks for the crypto setting twice. Root request 3,180 KB.

## Code example
```csharp
// module/key/code/Default.cs: one count, each asker by its own number
lock (_gate)
{
    if (_working < parallel) { _working++; return; }
    left = _left.Task;
}
await left.WaitAsync(cancellation);
```
