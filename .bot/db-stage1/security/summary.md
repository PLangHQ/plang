# security summary: db-stage1

**Version:** v4 (run 1 of stage 1, e202c67f3). v1 and v2 read the plan, v3 the code.

**What this is:** plang's database module. Run 1 builds SQLite opened with a list of what each action's statement may
do, and `table` as a kind of list. Security checks the connection and its list.

**What was done:** v3 read the code and attacked the lists: pass. v4: only tests changed since; read them, and probed
for statements SQLite runs without asking the list. Those found are no-ops. `v4/result.md`: **pass**. Three low, latent:
(1) a connection can have two holders, high if actions run before run 2 fixes it; (2) `temp` is reachable by `query`'s
pragmas, a no-column read and `drop … if exists` (with events, along with v2's E-C1); (3) nothing interrupts a statement.

**Next:** at run 2 check 1 first, then the list before every read of an open answer, interrupt, the setup table's
refusal (also a read with column `""`), `View.Send` on SQL values, `query`'s pragmas pinned by name.

```sql
drop table if exists hidden   -- under select: refused if a temp table has the name, else succeeds
```
