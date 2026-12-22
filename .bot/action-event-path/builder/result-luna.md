# action-event-path — measured again on gpt-6-luna (runtime2 as it is, e2d4485ee; fresh builds, cache skip, scratch apps)

Question: with Luna as the writer, does runtime2 already build `before/after action … call X` right by itself, and if not, does the branch's teaching fix it?

Same wordings as `result.md` (A–L; B, C and Mark have `write out` steps after the bind). The script is `Tools/Build/measure-event.sh` (committed on `identity`): one fresh app per build, `cache: skip`, the key from the vault.
Right = the step is ONE `on.event` whose Event, When and called goal are what the words say, no action extra or missing; for Mark, also the other steps (`variable.set`, three `output.write`) as written.

| | November, nano, runtime2 binary | now, Luna, runtime2 (e2d4485ee) |
|---|---|---|
| A–I x3, action's start | 6/27 | **26/27** (A 2/3, B–I 24/24); 1 miss is the When, not the path |
| A, 12 more builds | – | 12/12 |
| Mark x5 | 0/5 | **5/5** (steps `variable.set`, `on.event`, three `output.write`) |
| J `after step` → step.on.start | 1/3 | 3/3 |
| K `before each goal` → goal.on.start | 0/3 | 3/3 |
| L `before the app starts` → app.on.start | 3/3 | 3/3 |

A in all: 15/16 (3 builds of the first run + 12 more + the one miss). The one miss, A run 3 of the re-measure: `on.event(Event=%!app.module.output.write.on.start%, When="after", Action=goal.call(Name="Mark"))` for `before action output.write call Mark`. The Event is right, the When flipped to `after`. It did not repeat in 12 more builds of the same step. The writer's raw answer for it was not kept (the dump was not on); the one build's `.pr` is gone with its temp folder.

No path misses at all: none wrote `%!app.type.step.on.start%` or `%!app.output.write.on.start%` for an action step, the wrongs of November. The branch's teaching is about the path, and the path is already right, so I did not build the AFTER side. Not done: the branch merged with runtime2, its three ideas on top, re-pinned. Say so and I do it; the numbers cannot tell the two sides apart when BEFORE is already 26/27 and 5/5.

Cost per build (the writer's own numbers, `%answer%` of its `llm.query`): PromptTokens 6,611–6,964 for a one-step goal, 8,521 for Mark; CompletionTokens 61–175 (Mark 226–527, Luna's thinking billed as output); CachedTokens 2,402 or more; time 1.1–2.5 s per build, Mark 2.5–6.2 s. Cost is empty until the price row.

Two builds of the first run (A runs 1 and 2) were not built because the vault did not answer under load; they are not counted as misses, and A was built again (the script retries up to 8 times now). A's run 3 of the first run was right, so A has 16 builds in all. Raw lines: `measure-luna-before.txt`.
