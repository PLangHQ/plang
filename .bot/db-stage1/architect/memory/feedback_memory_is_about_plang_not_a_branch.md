---
name: feedback-memory-is-about-plang-not-a-branch
description: "A memory note is about plang's architecture, how we code and what to watch out for, never about one branch, since all containers are to share it (Ingi, 2026-12-29)"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 9c9bcadc-faae-4e97-9de8-b57374f514f0
  modified: 2026-12-29T19:20:42.711Z
---

Ingi, 2026-12-29: "I think they should all share the same memory, because the memory you get is all about the architecture of [plang]. It's not specific, or it should never be specific about that branch. It's all about the architecture, how we code things, what to watch out for, and those kind of things. So that's very important to share between all the containers that get started."

**Why:** a new branch's container starts from a copy of the role's memory, and nothing it learns goes back. What one architect learns is gone for the next.

**How to apply:**
- Before writing a note, ask: does this help an architect on another branch? If not, it belongs in `.bot/<branch>/architect/summary.md`.
- What a branch taught goes in as the rule it taught, with the branch at most as the example.
- Until the memory is shared (host has been asked for it), send each new or changed note to `host` before the branch is closed: [[workflow-start-the-next-bot]].
