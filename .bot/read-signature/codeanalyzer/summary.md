# read-signature — codeanalyzer

**Version:** v1, at 7b679f053 against runtime2 bb2ff1a1e. **Verdict: PASS.**

**What this is.** `%config!signature%` right after `read file` answers who signed the file.

**What was found** (details in `v1/report.md`): nothing blocking. Changed values name nobody; asking binds nothing;
`!` reads cost the same. Open: `set %x!note%` on an unused file still names the signer; four name checks could be one
member on `content`. Decision 4 came after the reviewed commit.

```csharp
if (value == null && member.Name == nameof(data.@this.Signature)
    && await previous.Peek().Fact(key, previous) is { } signature) return signature;
```

**Next:** coder builds decision 4; then `./dev.sh full`.
