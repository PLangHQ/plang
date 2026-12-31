# codeanalyzer v8: plang.js stage 2a, after the auditor

Scope: `1168f010e..cb018a5b8` — `2774ad568` (A1 to A5) and `95f4d2bc3` (the merge of runtime2, only the branch's side of it:
`js/plang`, its tests). The merged runtime2 code had its own review.

Passes: OBP and smells, simplification, readability, behaviour (signed bytes against `ToSigningBytes`, the layer reader
against `data/schema/signature.cs`, every member read off a DOM node), deletion, then the bench parts the diff touches.
