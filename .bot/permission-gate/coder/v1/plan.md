# permission-gate: how it is built

The plan is `../../architect/plan/start.md`. This is the shape in code, one commit each.

1. **One answer (10).** `path.Authorize` answers null when the app may, else the answer to hand back whole. Both `AuthGate`
   go. `Sandbox.Hold` answers the same way, since its caller read a waiting question as a yes too.
2. **The gate.** `Authorize` runs the check with its events. When that says ok, it asks the app's `IPermission` for the same
   place and verb, on a check of its own, with no action started, so no event runs. That answer is the gate's.
3. **The listing.** `path.List` (file) walks folder by folder, widest first, as the OS's own recursion orders it. A folder
   that can't be read, or a link to one, goes to `skipped` on the answer.
4. **How long.** `give`: `Run` goes, `Always` comes. Neither: for the run. Both: refused by `Validate` at build (a literal
   `Always=true`), and by `Start` at run. The permission's own `Run` is worked out from the two.
