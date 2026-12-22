# 84: is a .pr's own view needed? — the architect's own read

Written before reading the codeanalyzer's, to compare.

## The chain

1. The two leak tests are green before the view: `save %MyIdentity% to me.pr` writes a file whose whole content is `"%MyIdentity%"`; the llm setting the same (the coder's run).
2. Why? A value that holds a variable is written by the view's `Template`. The store view keeps it as written: "the value as written: a template's text, a reference's name, as the step gave them" (`View.cs:199-200`, its `Settle` at `:202-203` answers the Data itself). Only the views that use a value (Out, Debug) settle and open it (`View.cs:365-384`).
3. Why did 84's chain say it leaks? Its first link, "a step can write a private key into a .pr", came from reading the encoder (`goal/this.Item.cs`, writes any item) and the file channel (`channel/type/file/this.cs:41`, a format by extension), not from what the store view does with a reference, which I had read at `View.cs:192-203`. Nothing was run. The same wrong link made "the llm key leaks on runtime2 today".
4. Can a step bring an opened value (no variable) to a store-view write at all? A step hands an action its values through variables (`%x%`, `%!data%`, `%!goal.current%`), each a reference, and a template is kept as its text. A literal can't hold a key. So a step's `.pr` holds names, and the store view's "kept as written" is the guarantee. Only plang's own code writes an opened value in the store view: the databases (`store/sqlite/this.cs:295`).
5. So the stage 1 test that went red under 83 was right to go red: it encodes the identity's value in the store view directly, which only plang's databases do, and they must keep the key.

**Root:** nothing leaks; 84 guards a door no step can open. 84 is not needed.

## What I'd do

- Take out `View.Build` (uncommitted, the coder's). No .pr writer or reader changes.
- The two save tests stay, as guards of the real reason: a step's `.pr` keeps a variable as its name, never its value.
- The stage 1 test: in Out, Snapshot and Debug the identity holds no private key; in the store view, plang's databases', it does.
- The backlog note on the `.pr` format writing any value stays a pattern-9 smell, not a leak.
- 84 is replaced, and I say so to Ingi plainly: I sent it on a chain whose first link I didn't verify.

## Comparison with the codeanalyzer's (read after this was pushed)

- **The same:** the store view keeps a step's value as written; no step door gives the store encoder an opened value; drop `View.Build`; keep the save tests as guards; the stage 1 test says the store view holds the key.
- **Better in its:** it ran a probe of five doors, the strongest a list holding an opened identity (`list.add %MyIdentity%`, then `save %l% to d3.pr`): every file holds only the variable's name. And it adds that list case to the guards. Mine was read only.
- **Lesson:** a chain's first link is a run, not a reading. The codeanalyzer settled in one throwaway test what two readings (84's and mine) argued about.
