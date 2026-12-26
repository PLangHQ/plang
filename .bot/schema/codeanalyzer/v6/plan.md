# v6: decisions 54 and 56 to 75 (08ea45d5b to e1c1da722), read at the end state

1. Whose decision is each touched line (patterns 2 and 12). Files whole, first `data/Operator.cs`, `type/schema/**`,
   `type/rule/**`, `dict/this.cs`, `null/this.cs`, `type/this.cs`. The architect's 74 and 75 read after this pass.
2. Shape smells and the parked list; simplification; readability.
3. Behaviour: throwaway C# probes. Root cause against symptom.
4. Mutations in a scratch worktree; sweep and `plang --test`.
5. Cost: the first rule on a field; 63's keyed hash on number, datetime, duration, time, binary; bench parts.
