# plang.js stage 3a: the tests (written)

Brief: `../../architect/plan/brief-tests-3a.md`. One test per row of `test-coverage-3a.md`, in
`PLang.Tests/Wire/js/plang/`.

| File | What |
|---|---|
| `Site.cs` | now writes `element`, `event` and `navigate` records; `Call` (of an element) became `Element` |
| `ElementTests.cs` | `show`, `hide`, `remove`, `focus`, `scroll` on one and many; a `call` naming an element |
| `EventTests.cs` | actions in order, gone with its element, no match, an action that fails |
| `NavigateTests.cs` | push, replace, step, reload, another site or protocol |
| `BeforeAfterTests.cs` | only `false` stops (submit, click, goal call, error show); after |
| `GoalTests.cs` | the depth limit |
| `ShowTests.cs`, `FailureTests.cs` | 2a's element asks moved to `element`; a write with no verb is `replace` |

How they were checked: against a throwaway 3a patched into the built JavaScript in the test's bin folder (never
committed, the build output restored after), all of them passed.
