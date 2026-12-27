# permission-gate — tester

**Version:** v1. **State:** waiting for the fix of security's find (decision 49).

## What this is
An app can't open the permission gate for itself. The tester: the gate run, the llm live, do the tests catch a broken
gate, four flaky tests, and two cases that need a user other than root.

## Done
`v1/result.md`: the gate and `plang --test` clean at cfc2f2c5d; llm tests live, 405 of 405; 11 of 12 faults caught;
the four flaky tests (three are the test's fault, `S537` not decided); the non-root cases behave as planned.

## Next, on the fixed head
The gate again; the faults on the gate, the write and the listing again (the code changes under them); the 12th fault
(a link into a store not left out of a listing) against the Runtime tests too. Then `verdict.json`, `test-report.json`
and coverage.

## Code example
A fault and what catches it:
```
return given.Success && !given.Exits ? null : given;   // the gate's second ask
return null;                                            // the fault: 21 tests red
```
