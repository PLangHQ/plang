# auditor: permission-gate

## Version
v1, at d221702b8 (code as of 115db7de7) against runtime2 3911f1222.

## What this is
An app could open the permission gate for itself through its own events. Now events can only refuse, the disk takes the
place the gate judged, `give` lasts for the run unless the step says longer, and listings skip and name folders.

## What was done
PASS, by reading only. Findings in `v1/report.md`, all minor or nit. The one worth fixing: listing a path that is a file
still asks the disk by name (decision 70). The merge still waits on the tester's verdict and the codeanalyzer's bench.

## Code example
`PLang/app/type/item/path/file/this.Operations.cs:149`, after the gate judged `top`:

```csharp
if (entry == Entry.file && filesystem.IsFile(top))   // by name; Stat(top) asks in the held folder
```
