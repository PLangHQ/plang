# plang.js stage 2a: the tests (written)

Brief: `../../architect/plan/brief-tests-2a.md`. One case per row of `test-coverage-2a.md`, in
`PLang.Tests/Wire/js/plang/`, on stage 1's harness.

| File | What |
|---|---|
| `Site.cs` | the stand-in server's pages and answers, written by plang's serializer; the names a page stands on |
| `Page.cs` | now also shows a `Site`, records its requests, streams answers line by line, cuts a connection |
| `SendTests.cs` | forms, links, the header signature, the contract, a signature per send, what stays the browser's, `on.submit.before` |
| `ShowTests.cs` | `plang-target`, the page and history, the five writes, same id, line by line, scripts, text |
| `GoalTests.cs` | `app.goal[address].call`, `on.call.before/after`, `*` and `**` |
| `FailureTests.cs` | errors answered, dropped connection, wrong line, size cap, no match, unknown verb |

How they were checked: against a throwaway `start.js` put in the test's bin folder (never committed, deleted after),
all of them passed; with its error handling emptied, the failure tests went red.
