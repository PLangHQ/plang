# schema — tester

**Version:** v1. **State:** done, verdict pass.

## What this is
A schema file is a plang type: `set %form% = %request% as createUser.schema.json` checks the data and makes it one.
The tester's job here: do the tests hold what they claim, and the gate.

## Done
`v1/result.md`: runs, cuts, findings 1 to 11, the gate on 16d6702a6, coverage. Findings 1 to 9 are mended;
10 and 11 are minor. Also `v1/verdict.json`, `v1/coverage.json`, `../test-report.json`.

## Next
Security, then what the auditor left before the merge.

## Code example
The test that stayed green with the feature off, and what mends it:
```
- set %form% = %request% as createUser.schema.json
- write out %form.phnoe%, on error call Noted
- assert %message% contains "phnoe"        / a plain dict stops the same way
- assert %message% contains "createUser"   / only a createUser does
```
