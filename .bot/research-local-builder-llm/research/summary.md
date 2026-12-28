# research: local-builder-llm

**Version:** v1

**What this is:** Ingi's idea: a local, fine-tuned LLM builds PLang code instead of a cloud model. How small can it be?

**What was done:** Research only, no code changed.
- runtime2's builder already splits the work: decider (`os/system/builder/BuildGoal/Decide.goal`), then one formal
  line per step from the LLM (`BuildGoal/Properties.goal`), checked by `build.match` (`Start.goal`).
  The endpoint is a setting (`PLang/app/module/llm/setting/this.cs`).
- So the model has to write formal lines, not `.pr` files.
- Position: pursue. Nothing is measured yet.

**Next:** baseline with untrained small models on recorded build requests, then fine-tune. Waiting on Ingi: offline
builds for every PLang developer, or cheaper builds for our own bots?

Full notes: `/shared/research/local-builder-llm/notes.md`.

**Code example** (the output the model must produce):
```
[0] file.read(Path="notes.txt"); variable.set(Name=%content%, Value=%!data%)
```
