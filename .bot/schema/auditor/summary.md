# auditor: schema

## Version
v1, at 586520cdc against runtime2 a9fe0e380.

## What this is
`schema`: a json schema file, or fields written in the step, is a plang type. Data made of it is checked then and at
every later write, keeps the type, and is sent as plain data. This audit read the whole branch against its plan.

## What was done
FAIL on two things to settle before the merge, neither a wrong behaviour: additions to the locked core with no recorded
yes from Ingi, and no list of what the docs must say. The findings are in `v1/report.md`. The plan's 46 plang tests and
the surface tests pass. No production code changed; the probe test was removed.

What is left: the architect takes the additions to Ingi and gathers the docs notes. Then the auditor confirms, with no
new audit unless code changed.

## Code example
What the golden doesn't see, and so was never counted (`type/item/variable/code/Hop.cs:126`):

```csharp
private protected virtual System.Threading.Tasks.ValueTask<string> Place(global::app.actor.context.@this context) => new(Text);
```
