# decider-model, builder

**Version:** v1

## What this is
The decider now asks with its own model (`%!llm.decider.setting.model%`), not llm's. The coder made the C# change; the builder's own `.pr`s still held the old option's default.

## What was done
- Rebuilt `os/system/builder/BuildGoal/.build/{decide,start}.pr`; no `model` default left, same actions on every step.
- Proof passed: both keys pasted, then two builds with no key, both succeed.
- `./dev.sh full`: only the known root-only red (counts in `v1/result.md`).
- Minor change: a rebuild only, no teaching or prompt edited.

## Code example
```diff
  llm.decider(State=%state%, Question=%questions%)
- default: model = "jev-latest"
```

## What's next
Codeanalyzer review.
