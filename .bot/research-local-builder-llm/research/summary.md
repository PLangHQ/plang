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

**Round two:** 5,000 generated examples (English and Icelandic, labels right by construction) added to the 1,111.
Every value exact, round one → round two:

| set | action given | 6 actions offered |
|---|---|---|
| unseen Icelandic wording (92) | 58% → 86% | 26% → 59% |
| unseen English wording (94) | 70% → 93% | 50% → 78% |
| test steps (383) | 89% → 89% | 85% → 85% |
| non-test goals (73) | 71% → 70% | 67% → 66% |

The data helps where it covers. Non-test code did not move: 15 of its 73 steps use an action or property the
generator never made; the rest are 79% exact. The unseen-wording sets have the same author as the training data.

**The bar (Ingi):** the cloud model is at 98%+. The 270M model is at 66% on non-test code, so it is not enough, and a
plain accept/refuse check does not lift what it keeps above 94%.

**Next (waiting on Ingi):** either one test of a larger model (~0.6B) on the same data and steps, or park the idea.

Scripts, result rows and full notes: `/shared/research/local-builder-llm/`. No production code changed.

**Code example** (a gold pair the model is scored on):
```
read file 'own/x.txt', write to %read%
  -> file.read(Path="own/x.txt"); variable.set(Name=%read%, Value=%!data%)
```
