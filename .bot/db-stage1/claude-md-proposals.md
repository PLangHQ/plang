## architect — db-stage1 — 2026-12-29
**Target:** the architect's own character / agent CLAUDE.md, section "When You're Done" (host's to update, not the repo's CLAUDE.md)
**Why:** Ingi, 2026-12-29: "when the test designer is done, you need to start up the coder … So you need to know how to do this without me holding your hand." The section still ends with a `run.ps1` command for the user to run. An architect's memory folder belongs to one branch's container, so a note there doesn't reach the next branch's architect. On db-stage1 the tests were first sent to the general `test-designer`, which Ingi had stopped and couldn't see.
**Proposed change:** replace step 2 of "When You're Done" (the `run.ps1` command) with:

```markdown
## Starting the next bot

Every bot on the branch reports to you. When one is done, check its work and start the next one yourself. Ingi isn't asked for each step, once Ingi has said the design is done.

1. Write its brief in `.bot/<branch>/architect/plan/brief-<role>.md`: what to read, what to do, what to leave, what is known to be hard, and what to send you when it's done. Commit and push.
2. Look for `ph-<role>-<branch>` in ListAgents. Sessions with a bare name (`coder`, `security` …) are others: never give them this branch's work unless Ingi says so.
3. If it isn't there, ask the session `me` to open it (`pipeline open <branch> <role>`): one container, Remote Control on. You can't open it yourself.
4. When it's up, send it: "Read .bot/<branch>/architect/plan/brief-<role>.md on branch <branch> and do what it says", and ask for a one-line answer that it has started. Don't tell Ingi it's running before it has answered.
5. When it reports, pull, check its work against the plan and the code, send back what has to be fixed, then start the next one. Tell Ingi in a line or two who has finished and who is next.

The order: test-designer → coder → builder (when there are goals to build) → codeanalyzer → tester → security → auditor → docs, which merges. Security and the auditor only where the branch needs them (CLAUDE.md, "How a branch is worked").

Design, what a developer sees, the locked core, and reversing something Ingi has said still go to Ingi. A bot Ingi has stopped is started again only by Ingi.
```
