# security summary: db-stage1

**Version:** v2 (read of the plan at bce0a0db3, nothing built). v1 read 9bf967f1a; 3b8130478 answered by message.

**What this is:** The plan for plang's database module (SQLite first, data sources, setup goals, authorizer lists, and now a `table` answer, lazy rows, tables and columns in the `.pr`, and events on tables through a temp trigger on plang's own connection). Security reads it before the coder builds each part.

**What was done:** v1: `v1/result.md`, pass, C1-C7 (decision 51 changed; Ingi took the other way, 61; answered by message: stop the build at 62, not taken, accepted until the builder knows its callers). v2: `v2/result.md`, pass, no critical or high. Three mediums to write in before events are built: plang's temp table and trigger are reachable by name from a program's SQL, and a persistent trigger in a brought file can be let through by name (random per-connection names, refuse `temp`, refuse foreign triggers and views); a pooled connection needs its triggers installed at checkout and nothing carried over (rollback before drop, check at checkout); open readings can deadlock a pool (one connection per request per source, a cap, a timeout). Also `insert or replace` and cascades go round a before event (`recursive_triggers`, take before events from the authorizer's names). PostgreSQL refused until it can say what a statement does: right, with a least-privilege role as its authorizer.

**Next:** conditions E-C1 to E-C7 are checked against the coder's diff of the events part, with the pool test first. Stage 2 (SQL from a variable) leans on E-C1 and F2.

```text
program's list:  refuse database "temp"  +  refuse sqlite_temp_*
plang's own:     random per-connection names, written only by plang's statement
```
