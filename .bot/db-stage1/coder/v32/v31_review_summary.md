# v31's review (codeanalyzer, round 1): FAIL

1. **Fault:** `Setups.Order` moved up every goal whose name is a word of a step of `Setup`, so `Users` was built before `ShopTables` and a
   first build stopped.
2. `Always(step)` is the step's own member, not a data source's.
3. Names: two `Its`, `its_`, two `Written`.
4. A goal with no `Setup` got a new list at every ask.
5. A data source made twice was refused as "shop and shop would have one database".
6. For the architect, not blocking: what has surely run before an action (`Set`, `Walk`, `Held`) belongs to the goal's steps.
