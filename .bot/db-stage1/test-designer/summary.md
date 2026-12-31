# test-designer, db-stage1

**Version:** v1

**What this is:** the tests for stage 1 of the database module (SQLite, `table`, data sources, Setup). Nothing of the
module is built, so the tests are the contract the coder works to.

**Done:** 79 rows of the plan's stage 1 tests, mapped in `test-plan.md`.
- 26 plang rows in `test/plan/db/`. They have no `.pr` yet: `plang --test --test.list=plan/db` says 26 could not load.
- `TableTypeTests.cs`: the three tests of the old rule (`.rows`, `.headers`, `.count`, never `%t.name%`) are replaced by
  the new one. 22 cases red, 5 green that still hold.
- The other C# rows are stubs (`Assert.Fail`) in `PLang.Tests/Modules/App/Modules/db/`; each comment says what to set up
  and what to expect. They compile and are all red.
- `.gitignore`: what rows 16a and 16c write while they run.

**Code example:**
```plang
Start
- set data source users/%user.id%
- insert into log in data source data, line="third"
- call Second
```
```cs
// the plan's contract, one assertion focus per test
[Test] public void CalledUnderAUser_ReadsThatUsers() => Assert.Fail("Not implemented");
```

**Next:** coder. First the authorizer (`SqlAllowListTests`, row 19b) and `table` (`TableTypeTests`). The words in the
plang steps are what a developer would write; whether the builder maps them is measured when it is taught.
