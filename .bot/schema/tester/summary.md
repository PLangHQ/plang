# schema — tester

**Version:** v1. **State:** in progress: findings are in, the gate and the verdict are not.

## What this is
A schema file is a plang type: `set %form% = %request% as createUser.schema.json` checks the data and makes it one.
The tester's job here: do the tests hold what they claim, and the gate.

## Done
`v1/result.md`: what was run, what was turned off, what went red, findings 1 to 10, what was not run.
Findings 1 to 4 are mended. 5 to 9 are with the test designer. 10 is minor and new.

## Next
When the test designer's and the coder's pushes are in: 6 to 9 once more in both builds, a look at each new cut, every
C# project, `plang --test` whole, then `verdict.json` and `test-report.json`.

## Code example
The test that stayed green with the feature off, and what mends it:
```
- set %form% = %request% as createUser.schema.json
- write out %form.phnoe%, on error call Noted
- assert %message% contains "phnoe"        / a plain dict stops the same way
- assert %message% contains "createUser"   / only a createUser does
```
