# test-designer summary: permission-gate

**Version:** v1

## What this is
Tests for the plan that stops an app opening the permission gate for itself (an event or its own goal turning a refusal
into a yes), lets a recursive listing skip what it can't read, and turns `permission.give`'s `Run` into `Always`.

## What was done
Tests for every row; see `test-plan.md`. Nothing under `PLang/` or `os/` was touched.

C# sweep: 28 failures. 27 are the expected reds (21 gate, 2 listing, 4 `Always`). The other is
`ModulePageTests.ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: tests here run as root, so a file with
no mode bits is still read. Types, Wire, Data, Generator, Runtime are green.

## Code example
A refusal is checked on what happened, not only on the error: the secret's content is never held, the file on disk is
unchanged, the url's server got no request.

A test that gives says which it means, not which option spells it:
```csharp
Make.Action(context, "permission", "give", [Whom(context, to), On(context, path), .. context.ForGood()])
```
A ready Data handed to `Make.Action` keeps its own name, so it is born with the option's name.

## After the architect's review
Rows 11 (timeout clause), 14, 14b, 22b and 24 to 27 added; see `test-plan.md` for colours.

## Next
- After the coder's `Authorize` commit: change the tests that call it (Success true becomes null) and drop `AuthGate` from
  names and comments.
- Builder builds `test/plan/permission-gate/`.
- Coder implements stages 1 to 3. After stage 3, `ForGood`/`ForTheRun` can be replaced by the options themselves.
- Open for the architect: row 13e (see the report sent), row 11's reading of "answers after a timeout".
