# decider-model, builder

**Version:** v2

## What this is
The decider now asks with its own model (`%!llm.decider.setting.model%`), not llm's. The coder made the C# change; the builder's own `.pr`s still held the old option's default.

## What was done
- v1: rebuilt `os/system/builder/BuildGoal/.build/{decide,start}.pr`; no `model` default left, same actions on every step.
- v1: proof passed: both keys pasted, then two builds with no key, both succeed. `./dev.sh full`: only the known root-only red (`v1/result.md`).
- v2 (after codeanalyzer v1): checked the coder's `Decide.code.md` edits; removed a stale "Open" note and completed the cache key's list. Markdown only, nothing re-run.
- Minor change: a rebuild and a doc, no teaching or prompt edited.

## Code example
```diff
  llm.decider(State=%state%, Question=%questions%)
- default: model = "jev-latest"
```

## What's next
Codeanalyzer's second look (v1 was FAIL on the coder's test, fixed in coder v2).
