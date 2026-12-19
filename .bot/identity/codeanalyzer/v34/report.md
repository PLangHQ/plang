# codeanalyzer v34 — f62af0c43 (v33 note 1)

Verdict: **PASS**. `variable/this.cs:205` makes the miss's `Error` directly (key VariableNotFound, 404); no exception is made. Sweep: Modules baseline red only; `plang --test` 324/323/0/1. Note 2 left (assert/code/Default.cs untouched by the branch): accepted. Finding 4 still open with Ingi. One nit: the message text is now a second copy of `VariableNotFoundException`'s (shortened); fine while the throwing sites are the partial-template ones.
