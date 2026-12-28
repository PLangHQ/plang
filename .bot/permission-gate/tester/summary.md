# permission-gate — tester

**Version:** v2. **State:** PASS.

## What this is
An app can't open the permission gate for itself, and what the gate allowed is what the disk touches, even when a link
is moved afterwards (decisions 49–76). The tester: the gate, the llm live, do the tests catch a broken gate or disk, the
race rows, and a run as a user who isn't root.

## Done
`v2/result.md`: gate and live llm green on 9bb0389ad's code (one root-only red); race tests green 14 times; non-root
cases behave; 27 faults at d221702b8, 21 caught, 4 untested guards, 2 unreachable. `v1/result.md` is the first round.

## Open, none blocks
- `filesystem.Look` has one test: turn it off and only the program-through-a-link case goes red.
- Four guards can be removed with every suite green (`v2/result.md`).
- Modules suite takes 3m10s; runtime2's whole sweep is on record at 63.8 s. Not compared like for like.

## Code example
A fault and what catches it:
```
if (IsAt(handle, p.Absolute))   // an opened file is looked at
if (file != null)               // the fault: 6 tests red
```
