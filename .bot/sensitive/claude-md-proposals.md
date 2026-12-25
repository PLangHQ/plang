## architect — v1 — 2026-12-25
**Target:** /CLAUDE.md
**Why:** A secret (`sensitive`) now goes out only when the step names it, and is `****` wherever it's shown. A new module or a new sender that doesn't know the rule sends `****` and nothing says so (the auditor's finding 3), and code that takes `ToString()` for a value's text was the cause of most findings on this branch.
**Proposed change:** in "Runtime2 Conventions", after the bullet "A value always writes itself":

```markdown
- **A step that takes a value out of the program asks `View.Send`.** A request, a file, a program's input, a setting: the value is judged once (`View.Send.Judge(data, context)`), and what it answers is written in the view it answers, never read from the slot again. A secret the step names goes with its characters; one inside something bigger stops the step and is named (`SecretInside`). What is shown (output, an error, debug, an llm message) is written in `View.Out` and gives `****`. A sender that doesn't ask sends `****` with no error. **Never take `ToString()` for a value's text**: ask its `Letters`, which stop at a secret. Full rule: `Documentation/v0.2/sensitive.md`.
- **A real key never reaches a test or a log.** Check whether one is set with `[ -n "$NAME" ] && echo set`, never by printing it or a part of it. A test sets its own made-up key; with none set, plang takes the container's from the environment.
```
