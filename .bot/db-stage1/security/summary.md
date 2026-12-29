# security summary: db-stage1

**Version:** v3 (run 1 of stage 1 as built, a9b0eaef1). v1 and v2 read the plan.

**What this is:** plang's database module. Run 1 builds SQLite opened with a list of what each action's statement may
do, and `table` as a kind of list. Security checks the connection and its list.

**What was done:** read the sqlite classes and the table diff, attacked the lists with a throwaway C# probe (not
committed). `v3/result.md`: **pass**, no critical, high or medium. Three low, latent: (1) a connection can have two
holders, high if actions run before run 2 fixes it; (2) `temp` is reachable by `query`'s pragmas and by a no-column
read, to fix with events (with v2's E-C1); (3) nothing interrupts a running statement.

**Next:** at run 2 check 1 first, then the list before every read of an open answer, interrupt, the setup table's
refusal (also a read with column `""`), `View.Send` on SQL values. Events: E-C1 to E-C7 and finding 2.

```sql
select count(*) from hidden   -- temp table: SQLite names no database, IsMain says main
```
