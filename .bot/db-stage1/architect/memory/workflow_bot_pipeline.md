---
name: bot-pipeline
description: "Full bot pipeline — architect → test-designer → coder → reviewers → docs, branch flow, merge rules"
metadata:
  node_type: memory
  type: project
  originSessionId: 9c9bcadc-faae-4e97-9de8-b57374f514f0
  modified: 2026-12-29T19:17:45.954Z
---

How each bot is opened and handed its work on planghost: [[workflow-start-the-next-bot]].

## Pipeline Stages
**architect** (interactive) → **test-designer** (interactive) → **coder** → **codeanalyzer** (reviewer) → **tester** (reviewer) → **security** (reviewer) → **auditor** (reviewer)

- On reviewer FAIL: loops back to coder → restarts review chain from codeanalyzer (max 5 loops)
- On auditor PASS: **docs** bot finalizes, merges to target branch
- Architect & test-designer are interactive (Ingi approves plans). Rest runs autonomously.

## Responsibilities
- Architect creates the feature branch, writes the plan, commits.
- Test-designer writes failing tests (architect does NOT write test plans).
- Coder makes them pass. Reviewers validate. Docs merges.

## Branch Flow
`feature/x` → PR → `runtime2` → `run.ps1 release` → `main` (`.bot/` stripped)

For multi-piece work (e.g., builder-v2): piece branches merge to parent feature branch, not directly to `runtime2`.
