# codeanalyzer v3: plang.js stage 2a

Scope: `0aff8744d..d067359e8` (the coder's work on the brief), every touched `js/plang` file read whole, and the test edits.

Patterns first: a type per kind, decided at birth (2); the value answers (8, 12); the first asker loads (11); one door (7).

Passes: OBP and shape smells, simplification, readability, behaviour (announced throwaway probe in Chromium),
deletion test (guards removed together, the four test classes run), bench (`sweep`, `ptest`: a test-only and js diff).
