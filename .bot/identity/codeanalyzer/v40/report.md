# codeanalyzer v40 — 60d3a0c7d (wire.text born by the string branch; Make loses `text:`, `pr` → `built`) + ReadContext trace

## 60d3a0c7d — PASS
Sweep: Modules baseline red only; `plang --test` 325/324/0/0 stale/1 skipped. The string branch (`type/this.cs`, `new item.wire.text(...)`) is the only birth; `Make` has one shape again. `Declared` is one line (`new text(...)`), no branch: before, a re-declaration to a template type went through `Make`'s Template branch and came out a `wire.template`; now it always comes out a `wire.text`. The coder's claim (a marked string takes the content door at its read, a template is a birth fact, so a template is never declared over a text wire; `type/this.cs:395-396` is the only caller, `llm/query.cs:69` declares over a plain type) holds on the callers I read. Residual: if one ever did, the answer is a non-template (a `%ref%` stays literal text): the fail-closed direction, but silent. Not probed.

## ReadContext trace → `trace.md`
