# option-read v2: review of part 2 (3bc7b6274..71ffec8a5)

1. Read the runtime diff, then each touched file whole; five passes, ObpScan on touched types.
2. Architect's questions: reads after an effect; empty options; every `Given()` guarded; tests 10/11 that stay green with the change taken back.
3. Mutations (announced, reverted), the 12 plang tests, bench birth and request, all through `heavy`.
