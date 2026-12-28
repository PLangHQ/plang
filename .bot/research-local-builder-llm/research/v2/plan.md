# v2: test FunctionGemma on runtime2 data

Ingi: use runtime2 data, start with FunctionGemma, run it in the research container.

1. Action catalog from the runtime, train/eval pairs from passing test builds, split by file.
2. Baseline: the untrained model, with only the step's actions offered and with siblings mixed in.
3. A first fine-tune on the train part, scored on the same eval steps.

Throwaway scripts and notes: `/shared/research/local-builder-llm/`. No production code changes.
