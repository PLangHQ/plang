# tester v1 — PASS (7081f11dd)

`./dev.sh full`: C# 11,337 run (Modules 6685, Types 1112, Wire 698, Data 987, Generator 205, Runtime 1650), 1 red:
`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (root). plang 466: 465 pass, 1 skipped. llm live: the
same. The key is in neither log.

## By hand (formal; each read in a program of its own)
- json kept and read back: `%back.id%` 7, type `dict`.
- csv with rows: headers answer, type `table`, count 2. Column names only: headers answer, `table`, count 0.
- `orders2.json` saved from a file nobody looked into: same bytes. Saved after `%order.id%` was read: rewritten
  (indented, `1.50` → `1.5`, `2e2` → `200`), on runtime2 code too. The plan's row 2c says "never opened".
- Signed dict kept: verify right after the read says yes; after `if %config%` yes.
- `%signed!signature%` kept and read: verify yes twice, `%kept.identity%` is the signer.

Not a finding: `%rows[0]%` on a table is not there, on runtime2 too.
