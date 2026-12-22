# codeanalyzer v84 — 7794c35ba (171) and ba955f58f

Verdict: **PASS** on both. Sweep at 7794c35ba: Modules 1 red, every other suite green. The red is
`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, the known one.

## 7794c35ba — a call keeps the name its step wrote
- `goal.call`'s `Build` rewrote the authored name to an app-absolute address (a second copy of what `Find`'s join answers at run,
  frozen at the build's root); it goes, and `goal.Reference` with it (no other caller; grep).
- Mutation (reverted, tree clean): restored `goal/this.cs` and `module/goal/call.cs` to the parent's versions →
  `ACallBuiltAtOneRoot_RunsFromASubRoot` red (1 of 2 in the class). The pin calls the handler's own `Build()` and asserts the written
  name stays `Callee`, then finds it from a sub-root app: it guards the rewrite, not just `Find`.
- Root cause, not symptom: a producer's second copy removed; consumers unchanged. Diff smaller than the bug.
- A `.pr` already holding an address (leading `/`) still runs from its root; it changes when rebuilt (stated in the commit).
- Patterns 11/12: none.

## ba955f58f — PrFormatOutdated takes its source whole
- `PrFormatOutdatedException(reason, source)` reads `source?.Origin` itself; 21 sites pass `reader.Source`; no member on locked
  `IReader`. v82's nit closed. The old path overload is gone (no caller left). Patterns 11/12: none.

Open: the NRE `Pooling=false` probe and the 30-run flake loop (the line is released, load 13-19).
