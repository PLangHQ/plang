# test-designer, db-stage1

**Version:** v2

**What this is:** the tests for events on tables, the part of the database module built right after stage 1: a goal runs
for a step that updates, inserts, deletes or selects, with the rows it was. Stage 1 is built and merged; nothing of the
events is, so these tests are what the coder works to. (v1 was stage 1's own tests.)

**Done:** 21 of the plan's 23 event rows; E6 to E8 and E9 inside a transaction wait for stage 3. Table in `v2/result.md`.
- 14 plang tests in `test/plan/db/module/on/event/`, lines in `test/plan/db/start.goal`. No `.pr`: the builder's.
- 28 C# cases in `PLang.Tests/Modules/App/Modules/db/EventTests.cs`, with real assertions. All red.
- `EventSteps.cs`: the binding steps. The path of a table's moment is written once, in `Moment(...)`, since how it is
  reached (202) isn't settled.

**Not written:** E16b (no interface yet for a database to hand rows to an event) and E23 (no column can hold a secret).

**Code example:**
```plang
Start
- after phone in users is updated, call PhoneChanged user=%!data%
- update users, set phone="222" where id=%id%
- assert %message% equals "Anna, your number was 111 and is now 222"
```
```cs
await program.Does(Add("items", 3, "taken"), After("insert", "items", "Changed"));
```

**Next:** coder, once Ingi has answered 202. A table's own count in the goal is `%rows!count%`.
