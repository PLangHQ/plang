# auditor v10: plang.js stage 2a, after the coder's A1-A5 and the runtime2 merge

Scope: `38f450617..HEAD` in `js/plang` and its tests; the branch's C# differences from `runtime2`.

1. Read the round's diff and the touched files.
2. Seams: the wire the merge brought (`contract`, signature over a signature, escaping) against C#'s reader; A5 against C#'s call
   reader; A1's family (every DOM member on every node an input's name can stand on); A3's one answer and its callers.
3. Probe in Chromium where reading leaves doubt; run the plang.js tests.
4. Full gate not rerun (coder's on `b4d32e67c`): check no code moved since.
