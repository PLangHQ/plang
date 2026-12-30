# db-stage1: codeanalyzer summary

**Version:** v28 (run 7, the end, fifth round). **Status: PASS → tester.** HEAD `eb74a2ebf`.
Report: `v28/report.md`.

## What this is

A program has more than one database. Run 7's end: a database whose file is deleted or replaced while the program runs
does what a restart would, and no write answers success and is lost (decision 169).

## What was done (the review)

v24 to v27 reviewed the production code, its fix rounds and a test; it passed at v27 (`952d81059`). Tester v27 then found
two parts of the plan no test held: a parallel call on another actor (point 15), and a step under a setup that names its
database (point 24). The coder added tests only. v28: each new test goes red when its line in `source/list/this.cs` is
broken (announced, reverted).

## Code example

```csharp
await (await program.Run(Is(1), On(User), Order("hat"),
    As("call /Log as system in parallel", Do("goal", "call", ("Name", "/Log"), ("Actor", "system"), ("Parallel", true)), Set("task", "%!data%")),
    Do("task", "wait", ("Task", "%task%")), Line("own"))).IsSuccess();
await Assert.That(program.Ask(Lines)).IsEqualTo("system");
```

## Open, not blocking

- A backup copied over a database with `cp` isn't seen (`v24/report.md`): the architect's, whether the docs say so.
- The moved-link tests have no `RunOn(OS.Linux)`, and `Look` looks on Linux only.
