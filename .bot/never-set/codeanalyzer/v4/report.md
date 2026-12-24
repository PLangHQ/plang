# never-set — production C# after the final review — codeanalyzer v4

**Verdict: PASS.** `git diff 018f17390..18a19949a -- PLang PLang.Generators`.

- `VariableNotFound` suggestion words: fine.
- `Index.cs`, `IndexNotSet`: the message holds the program's own code text and the root's type name, no value. Fine.
- `Property.cs`: `new VariableNotFound(parent.Name)`, 404 where it was 400. Fine.
- `code/Variable.cs`, `NotFound(Name)`: **nothing relies on the name without `!`.** With the old `name` put back, only the
  returned Data's `Name` differs; eleven step forms over `%!nothing%` (read, text, set, deep write, add, get, exists)
  answer the same. It matches `Landed`, which already named it with the `!`. It is pinned now: J13 (18a19949a) names
  `%!foo%`.
- The rest is comments and code docs.

Tests: C# sweep at f32ba8a4d red only on the known `ATeachingFileThatCantBeRead…`; `plang --test` 341 pass, 0 fail,
1 skipped. After the two commits that arrived meanwhile (docs, J13): `NeverSetWriteTests` 21/21. No bench: nothing on a
step's ordinary path changed.
