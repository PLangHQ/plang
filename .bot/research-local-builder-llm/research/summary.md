# research: local-builder-llm

**Version:** v2

**What this is:** Ingi's idea: a local, fine-tuned LLM builds PLang code instead of a cloud model. How small can it be?

**What was done:**
- v1: runtime2's builder already splits the work into a decider, one formal line per step from the LLM, and
  `build.match`. So the model writes formal or actions, not `.pr` files.
- v2: tested untrained FunctionGemma 270M on runtime2 data (383 held-out steps from passing test builds). With only
  the step's own actions offered: right actions 70.8%, every value exact 12.3%. Not usable untrained.
- A LoRA fine-tune script is ready but has not run: its memory use (5.4 GB at batch 4) was too big for the shared box,
  and it was stopped at plang-architect's request.

**Next:** fine-tune on a rented GPU, or here in quiet hours with batch 1; score on the same eval split. Waiting on Ingi.

Scripts and full notes: `/shared/research/local-builder-llm/`. No production code changed.

**Code example** (a gold pair the model is scored on):
```
read file 'own/x.txt', write to %read%
  -> file.read(Path="own/x.txt"); variable.set(Name=%read%, Value=%!data%)
```
