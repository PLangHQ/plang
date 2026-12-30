# v32: the build's order, and four small ones

Pattern: the first asker loads it. The order isn't worked out when the goals are listed, where nobody can know it.

1. `build.goals` answers the build's own list, `build/goal/list/this.cs`, a program's structure (`list.structure<Goal>`). It answers its
   goals in order at each ask: the Setups, then what their data sources name as the code says it now, then the rest. The builder's loop
   reaches the second part when Setup is built, so no line of `Build.goal` changes. The count is known from the start.
   Not taken: a new line in `Build.goal` (the builder isn't in this run), and any rule over Setup's words.
2. `step.Always` (internal).
3. `Bound`, `IsThere`, `each`.
4. One list is kept for a goal with no `Setup`.
5. `The data source shop is made twice: one step makes it.` The build's refusal stands: the plan has it (`start.md`, 18b and decision 47).
6. Not moved, as the review says.
