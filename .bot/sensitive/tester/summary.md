# tester: sensitive

**Version:** v1. **Verdict:** PASS at 1cad7a1ae (parent runtime2 d200c5ae4).

**What this is:** a secret used by a step gets its characters or stops the step; only a showing gives `****`. Before,
`hash` and `verify` read `****`, so every password matched every other.

**What was done:** rows written by runtime2 read by the branch and the other way; the gate; mutations on decisions 20,
45, 66, 72, 77, 79, 84; a goal in plain words built by plang-builder and run. Details in `v1/result.md`, probes in
`v1/probe/`, the plain-words goal in `v1/person/`.

**Rerun at d105caf2c:** both findings fixed (decision 88), probes, person goal and `plang --test` pass. **Open:**
nothing; the screen's own call has no test, accepted by the architect.

**Example:**
```
- ask "Password?" secretly, write to %password%
- write out "%password%"                          / ****
- post to "...", header "Authorization: Bearer %password%"   / the characters
- save %form% to form.json                        / stops: form.password is a secret, name it by itself
```
