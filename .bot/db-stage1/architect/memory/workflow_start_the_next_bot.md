---
name: workflow-start-the-next-bot
description: "How the architect gets the next bot started on planghost, one at a time or the whole line as a chain, without asking Ingi each time (Ingi, 2026-12-29)"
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

**Two ways,** and the choice is made before the coder is opened: a role opened with `open` can't be run by the chain on that branch later (`host`, 2026-12-29).

1. **One at a time** (`pipeline open <branch> <role>`), where each bot reports to me and Ingi can see it in Remote Control. For the test designer always, and for a branch worked the heavier way, where the next bot stands on the last one's work.
   - Look in ListAgents for `ph-<role>-<branch>`. The sessions with a bare name (`coder`, `security` …) are others, on another machine: never give them the branch's work unless Ingi says so.
   - Not there: ask `me`, in one message, for one container: the role, the branch, Remote Control on. Ask one session, not `host` as well.
   - When it's up, send it: "Read .bot/<branch>/architect/plan/brief-<role>.md on branch <branch> and do what it says", and ask for a one-line answer. It can take a moment to show in ListAgents. Don't tell Ingi it's running before it has answered.
   - When it reports: pull, check its work against the plan and the code, send back what has to be fixed, then start the next one. Ask `me` to stop the container that is done (15 GiB of memory in all, and an open container keeps the branch's pod from closing).
2. **The chain,** for a small branch worked the lighter way: `pipeline chain [--builder] [--review "a b"|--quick] <branch> "task"`. It runs coder → [builder] → codeanalyzer → security → auditor → tester → docs with nobody in them, sends work back when a review fails (at most 5 rounds, 360 minutes), and says where it is in `pipeline status`. Ask `me` once: the branch, whether the builder is needed, which reviews, and the brief's path. **I commit nothing on the branch while it runs.** I read the work when it's through.

**The order one at a time:** test-designer → coder → builder (when there are goals to build) → codeanalyzer → tester → security → auditor → docs, which merges. Security and the auditor only where the branch asks for them ([[feedback-keep-the-line-quick]]).

**When the branch is done:** `pipeline down <branch>` (`me`) takes it all away and archives history and memory. It refuses when work isn't saved.

**Memory doesn't follow:** a new branch copies `characters/<role>/memory/` from the bots repo once, at that role's first start, and nothing is merged back. A note that later architects need goes to `host`, who keeps that repo: the file's text and its line in `MEMORY.md`. Do it before the branch is closed.

**What still goes to Ingi:** design, what a developer sees, the locked core, and reversing something Ingi has said ([[feedback-architect-directs-the-line]]). If Ingi has told a bot to stop, only Ingi starts it again. A line or two to Ingi when a bot has finished and who is next.

Related: [[workflow-bot-pipeline]], [[project-parallel-bot-setup]].
