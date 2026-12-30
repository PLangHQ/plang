# webserver, security

**Version:** v1, stage 1 (words and doubts).

**What this is.** Plang is to answer on the web. Stage 1 adds the actions' names and teaching and tries seven doubts;
no server is built.

**What was done.** Reviewed the diff against runtime2 and the plan as somebody who sends requests. **PASS** on
`82d686cfd`: nothing from outside reaches this code. `v1/result.md` has what the plan is missing; the findings are in
`../security-report.json`. A throwaway C# test over plang's own format was run and removed.

**The main one.** The plan puts a signed request's method and address in the Data's properties. Properties travel
with a value, so a server that writes on part of what it was sent signs a stranger's method and address:

```plang
/ %in% arrived signed; its first entry has method=POST, address=https://b.is/transfer
- set %z% = %in[0]%
- write out %z%          / signed with this app's key, those properties inside
```

Proposed: a request's signature carries its own contract.

**Next:** auditor for this stage; the architect takes F1 to F11 into the plan before stage 2 and 3. Stage 2's security
review starts from those.
