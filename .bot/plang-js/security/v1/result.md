# security v1: plang.js stage 1, PASS

Judged `8b926a624` against `bd90c71a3`. Read-only: no tests run, nothing mutated.

## Checked and holding
- **Reader:** depth 64, types from a fixed list, Maps for dicts and properties, a wire name is never taken. The dict-or-record guess can't be tripped by a dict built in JavaScript, since its entries are written as records.
- **Key:** not extractable; a silent database fails the signing and makes no new key.
- **Compiler:** the six SHA-512 values in `plang.js.targets` match `registry.npmjs.org` for 7.1.2.
- **C#:** the `long` and `decimal` text reads are caught when a lazy value is read (`type/item/source.cs:257`). The DevTools Data is born in System's context.
- **semgrep:** 28 findings in the repo, none in a `.cs` file this branch changed.

## Low (details in `../../security-report.json`)
1. A received signature is held unchecked (decision 29), and nothing marks it so.
2. A signed Data that changes afterwards is still sent as signed.

## For the later stages
- Stage 2: cap the size of a response; sign a copy per send; escape template values, since scripts in a written part run (decision 33) and any such script can sign as the user.
- Stage 3: a signature on a Data is not proof until it is checked. Audience, method and url are not signed yet.

## Not security
`screen/this.cs:317` catches `InvalidOperationException` but not the `AppException` `cdp.Send` now throws. It runs on a listener's own queue, which catches it.
