# security summary: db-stage1

**Version:** v13 (run 7's end, 916ce4f90). v1 and v2 read the plan; v3 to v12 runs 1 to 7.

**What this is:** plang's database module. Run 7: a program has more than one database (`create data source`,
`set data source`), one for each user. The end of the run: the cache key knows the data source, and a file deleted or
replaced while the program runs loses no write.

**What was done:** since v12 only tests changed. A temporary probe (removed) put a file with hostile triggers and a view in
a user's place while the program ran: all refused and rolled back. **PASS.**

- 10 (high) and 11 (medium) are fixed.
- **14, low:** with two programs on one database and the file replaced alone, emptying the old journal can erase the other
  program's write.
- Low, older: 2, 6, 7, 8, 9, 12, 13.

Details: `v13/result.md`, `v12/result.md`, `../security-report.json`.

**Next:** architect: run 7 is through its chain; 14 wants a docs line or nothing. The cached call whose goal picks its own
database is Ingi's.

```plang
- insert into orders in data source users/5, product="hat"   / the file was replaced: its triggers are held to the same list
```
