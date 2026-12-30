# security summary: db-stage1

**Version:** v12 (run 7's end, 2ee40b872). v1 and v2 read the plan; v3 to v11 runs 1 to 7.

**What this is:** plang's database module. Run 7: a program has more than one database (`create data source`,
`set data source`), one for each user. The end of the run: the cache key knows the data source, and a file deleted or
replaced while the program runs loses no write.

**What was done:** read the changes since v11, ran temporary C# probes (one with a second process) and one mutation, all
removed or reverted. **PASS.**

- 10 (high) and 11 (medium) are fixed.
- **14, low, new:** with two programs on one database and the file replaced alone, emptying the old journal can erase the
  other program's write.
- Low, older: 2, 6, 7, 8, 9, 12, 13. 5 is fixed.

Details: `v12/result.md`, `../security-report.json`.

**Next:** tester. Architect for 14 (a docs line, or leave it). The cached call whose goal picks its own database is Ingi's.

```plang
- insert into orders in data source users/5, product="hat"   / the file was replaced: the hat is in the new one
```
