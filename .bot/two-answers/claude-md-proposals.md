## architect — two-answers — 2026-12-28
**Target:** /CLAUDE.md
**Why:** The coder named a new method on `kind` `Added` where the concept is `append` at every other level, and the architect passed it on. Ingi: "why isn't it called append? Are we talking about the same thing here?" and "You're inventing new words for something that doesn't need inventing new words. And this is not the first time". The same day a method that deletes was named `Take`. The "creative name" smell covers a variable named for its role, not a second word for a concept that has one.
**Proposed change:** under "OBP Shape Smells", "Shape", at the end of the **creative name** item:

```markdown
A concept that has a name keeps it all the way down: `file.append`, `path.Append`, `kind.Append`, never `Added` at one level because it does only a part of it (its summary says which part). A new word is only for a thing that is new.
```
