# v21: the answer to codeanalyzer's v20

1. The name a step says is worked out once a run of the step, by whoever asks first (the step, or an event of it), and lies on
   the action's frame and the step's. A loop's items each have their own.
2. A step of `Setup` that names its data source by a variable also has its mark in the app's store, where the next start looks first.
3. The time of a `data` step split into its parts against 34c4702d1; what can go goes, the rest gets its number.
4. One member that says which data source a step names, the action's type asked by `ISql`.
5. The last data source made of a name with variables is kept, so steps on one user share it.
6. In the backlog. The small ones as written.

Tests first, red before the fix: an event's goal with the variable changed (two ways), an event before the step, an event after a
loop's step, and a second start of `Setup`.
