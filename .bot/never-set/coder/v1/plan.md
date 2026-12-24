# never-set, coder v1

The architect's plan (`architect/plan/start.md`) says what each place must answer. The shape:

- **Pattern: one question, one answer, on the element.** `variable.Missing(context)` says why a step that reads the
  variable can't; `variable.Unreached(context)` says why it read to nothing. The text, the variable's own read and the
  check all use them.
- **The action asks** (`action.Missing`), in its own dispatch, after `Stale` and before its handler starts. The
  variables its options read are found once per loaded action. The plan's place was the generated `__Live`; this is the
  same moment, needs no generator change, and records the failure on the frame with its parameters.
- **A clause asks through the same member**, before its moment only.
- **plang's own names** answer null when they hold nothing.

Stage 1: rows A-H. Stage 2: J (writes). Stage 3: K (an option its type refuses).
