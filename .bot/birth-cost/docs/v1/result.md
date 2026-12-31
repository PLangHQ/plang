# docs v1: birth-cost

- `Documentation/v0.2/architecture.md`: new "Finding a called goal" and "Loading a goal"; the old goal-resolution list, execution loop and dispatch kernel are replaced (the loop by a pointer to `execution-flow.md`); `Trace` is made at its first ask.
- `Documentation/v0.2/trace.md`: `Trace` is made at its first ask, its time and id ticks are the context's; the shape's types.
- `Documentation/v0.2/conventions.md`: relative goal calls don't fall back to the root; lazy loading; one `.pr` for each `.goal` file.
- `CLAUDE.md`: "No name is accepted from outside".

CHANGELOG: nothing a program's author sees.

Checked by reading the code; nothing built or run.
