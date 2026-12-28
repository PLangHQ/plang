# docs v1: loop-once

CHANGELOG:
- What follows a loop in its step never runs again after the loop, however it ended.
- A loop in an `on error` runs once for each item, and clauses in an `on error` take effect.
- A cancelled run still keeps what the ended action answered.

Read from the code at 824ea3bc3; not built or run.
