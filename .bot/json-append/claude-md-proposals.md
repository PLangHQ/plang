## architect — v1 — 2026-12-28
**Target:** /CLAUDE.md, a new section "How a branch is worked", before "Mutation Testing (announce first)"
**Why:** `last-answer` took about seven hours from plan to merge, most of it after its own code was done: the branch grew, and every small fix went through four bots. `two-answers` was worked a lighter way and took two hours. Ingi, 2026-12-28: "Yes, let's keep the lighter way. But let's keep in mind the other way, just in case", and "Okay, that sounds good" to when the other one is needed.
**Proposed change:**

```markdown
## How a branch is worked

**The lighter way is the default** (Ingi, 2026-12-28):

- **Only what the plan says.** What else is found goes to `.bot/architect/backlog.md`, unless the branch caused it. The boy scout rule still holds for the files it touches.
- **Tests first.** The test designer writes the plan's; a small fix's test is the coder's own, seen red before the fix.
- **One review, at the end.** Security and the auditor only where permissions, keys, signatures or what comes from outside are touched.
- **What hangs on the LLM is measured first,** then built.
- **One full test run per commit.** The coder's `./dev.sh full` on the last commit is the gate, reported with its counts and its reds by name. Nobody runs it again on the same commit; the tester checks what that run can't say.
- **A small branch gets two hours.** When they are up, the architect stops and tells Ingi what is left and what could be dropped.

**The heavier way** is a review after each stage before the next one starts, with security in from the design on. A branch needs it when a mistake early on is built on by all that follows (a new shape in the locked core, as `schema` was), or when it is hard to take back (encryption, permission, how data is saved). Size alone is no reason: a large branch is cut into small ones. The architect says at the branch's start which way it goes, and why.
```
