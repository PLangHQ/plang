# birth-cost: docs

**Version:** v1.

## What this is
A start and a request make each thing at its first ask, and a goal's `.pr` is asked about once when it loads. A program's author sees no difference.

## What was done
The loader, the trace and goal-call resolution are described as the code has them (`architecture.md`, `trace.md`, `conventions.md`), and the rule "no name is accepted from outside" is in `CLAUDE.md`. Details: `v1/result.md`. Nothing of `.bot/encryption/` went into the docs.

## Code example
```
load /start.goal:   the .pr's size and time (or: it isn't there) · its bytes
```
