Step text: `return %result%`
Formal: `goal.return(Data=%result%)`

Step text: `if %goal.IsCached%, return %goal.Cache%`
Formal: `goal.return(Data=%goal.Cache%)` — the return is the if's body: it goes inside the if's `{ }`, `condition.if(Left=%goal.IsCached%) { goal.return(Data=%goal.Cache%) }`, never beside the if.

Step text: `give %who% permission to read %path%, return it`
Formal: `permission.give(Identity=%who%, Path=%path%, Verbs=["read"]); goal.return(Data=%!data%)` — `return it` (or `return that`, `return the result`) hands on the answer of the action before it in the step, `%!data%`; it is not a bare `goal.return()`.

Step text: `end goal`
Formal: `goal.return()` — the goal ends here; its remaining steps don't run.

Step text: `end goal and previous`
Formal: `goal.return(Level=1)` — this goal and the one above it, which called it, both end.

Step text: `if %items% is empty, return`
Formal: `goal.return()` — a return that names no value; the body of the if: `condition.if(Left=%items%, Operator="isempty") { goal.return() }`.
