# decider-model, coder v1

The architect's plan is the plan (`../../architect/plan/start.md`).

Patterns: *one question, one answer, on the element* (which model the decider asks with is the decider's own setting) and *replaced, never added beside* (the option `Model` goes in the same commit).

1. Baseline, then the four tests in `DeciderSettingTests`, 1 and 2 seen red.
2. `Model` on `decider.setting`, tagged as `Endpoint`; the option goes from `llm.decider`; `TypeSafe` reads the setting.
3. What the option's going takes with it: its line in `os/system/modules/llm/decider.notes.md`, and in the surface golden (a module's action, decision 1).
4. Check: a decider row saved before this change (no `Model` in it) still reads, with its key.
5. The three docs, then `./dev.sh full` on the last commit's tree.
