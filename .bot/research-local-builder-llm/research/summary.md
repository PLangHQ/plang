# research: local-builder-llm

**Version:** v2

**What this is:** Ingi's idea: a local, fine-tuned LLM builds PLang code instead of a cloud model. How small can it be?

**What was done:**
- v1: runtime2's builder already splits the work into a decider, one formal line per step from the LLM, and
  `build.match`. So the model writes formal or actions, not `.pr` files.
- v2: FunctionGemma 270M scored before and after a LoRA fine-tune on 1,111 steps from passing test builds
  (3 epochs, about 50 minutes on a 4-core laptop CPU with no GPU, 3.8 GB peak, 15 MB adapter).

| every value exact / right action | before | after |
|---|---|---|
| 383 held-out test steps, 6 actions offered | 8% / 56% | 85% / 97% |
| of these, 77 with wording training never showed | 4% / 31% | 53% / 90% |
| 73 steps from non-test goals, 6 actions offered | not run | 67% / 90% |

**Read with care:** 80% of the held-out test steps have the same wording as a training step, so 85% overstates it.
Weak: new wording, long `{...}` / `[...]` literals, values the step does not spell out. A plain check (every value
written in the step, nothing lost) keeps 77% of the app steps local, and 87.5% of those kept match the build's label.
Untested: Icelandic steps (6 in the data), single-step speed, a larger small model.

**Side finding:** some test builds have `Expected` and `Actual` swapped, for example
`test/module/math/intdivsevenbytwoisthree` (`Expected=%quotient%`). The trained model wrote them the way the step says.

**Next (waiting on Ingi):** a second round with many more varied examples generated from the action catalog,
including Icelandic; try cutting long literals out before the model and putting them back after.

Scripts, result rows and full notes: `/shared/research/local-builder-llm/`. No production code changed.

**Code example** (a gold pair the model is scored on):
```
read file 'own/x.txt', write to %read%
  -> file.read(Path="own/x.txt"); variable.set(Name=%read%, Value=%!data%)
```
