---
name: workflow-start-the-next-bot
description: "How the architect starts the bots on planghost without asking Ingi; after the test designer the whole line runs in one go as a chain (Ingi, 2026-12-29)"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 9c9bcadc-faae-4e97-9de8-b57374f514f0
  modified: 2026-12-29T19:18:40.667Z
---

Ingi, 2026-12-29, on db-stage1: "each bot is basically reporting to you. So when the test designer is done, you need to start up the coder … when the coder is done, you start up builder or something like that, tester, security, auditor, docs, and so on. So you need to know how to do this without me holding your hand." This is a standing go for starting the next bot of a branch whose design Ingi has said is done.

**Why:** I had sent the db-stage1 tests to the general `test-designer`, which Ingi had stopped and can't see in Remote Control. Ingi had to ask where the work went, and to tell me to ask `me`.

I can't start a container: a bot's container has no `pipeline`, and its `podman` only reaches inside itself. The session `me` does it, and it isn't meant that an architect gets that access (`me`, 2026-12-29). The script and its README are in `/shared/orchestrator/v1`, which isn't mounted here; host owns them.

**The brief comes first, always:** `.bot/<branch>/architect/plan/brief-<role>.md`: what to read, what to do, what to leave, what is known to be hard, and what to send me when it's done. Commit and push. Example: db-stage1's `brief-tests.md`.

**All in one go is the way** (Ingi, 2026-12-29: "I think just all in one go. I don't really need to see them. They don't have to have remote control. They report back to you"). I had suggested one at a time for a branch where each stage stands on the last; Ingi chose this for that branch too.

1. **The test designer first,** opened by itself (`pipeline open <branch> test-designer`), since the chain doesn't run it. I send it "Read .bot/<branch>/architect/plan/brief-tests.md on branch <branch> and do what it says", ask for a one-line answer, and don't tell Ingi it's running before it has answered. When it reports, I check the tests against the plan.
2. **Then the chain,** asked of `me` once: `pipeline chain [--builder] [--review "a b"|--quick] <branch> "task"`: the branch, whether the builder is needed, which reviews, and the brief's path. It runs coder → [builder] → codeanalyzer → security → auditor → tester → docs with nobody in them, sends work back when a review fails (at most 5 rounds, 360 minutes), and says where it is in `pipeline status`.
   - **I commit nothing on the branch while it runs.**
   - Security and the auditor only where the branch asks for them ([[feedback-keep-the-line-quick]]).
   - A branch in stages: one chain for each stage, with its reviews, so a stage is reviewed before the next one is built on it. Each stage ends pushed: the pod may close in between, and the next one is then cloned fresh from GitHub.
   - **Leave docs out until the branch is finished:** ask for `--review` with the reviews named and no docs. `host` says docs merges by default and `me` says a chain never merges (both 2026-12-29), so don't rely on either. Passed means ready; the merge is mine to start ([[feedback-merges-are-mine]]).
   - I hear from it through `me`, who watches `pipeline status` and tells me when it has passed, stopped or has a question (`me`, 2026-12-29).
   - A role opened with `open` can't be run by the chain on that branch later (`host`, 2026-12-29), so never open the coder or a reviewer.
3. **When it's through:** pull, read the work against the plan and the code, then the next stage or the merge. Ingi gets a line or two.

The sessions with a bare name (`coder`, `security` …) are others, on another machine: never give them the branch's work unless Ingi says so.

**When the branch is done:** `pipeline down <branch>` (`me`) takes it all away and archives history and memory. It refuses when work isn't saved.

**Memory doesn't follow:** a new branch copies `characters/<role>/memory/` from the bots repo once, at that role's first start, and nothing is merged back. A note that later architects need goes to `host`, who keeps that repo: the file's text and its line in `MEMORY.md`. Do it before the branch is closed.

**What still goes to Ingi:** design, what a developer sees, the locked core, and reversing something Ingi has said ([[feedback-architect-directs-the-line]]). If Ingi has told a bot to stop, only Ingi starts it again. A line or two to Ingi when a bot has finished and who is next.

Related: [[workflow-bot-pipeline]], [[project-parallel-bot-setup]].
