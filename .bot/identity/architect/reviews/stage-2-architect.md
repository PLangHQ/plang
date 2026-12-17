# Stage 2 (42f67bf86): the architect's own read of the coder's fixes and questions

Written before reading the codeanalyzer's, to compare.

**1a. `Default.Key` reads the key row with `row.Value<text>()` instead of `Peek() is text`.** Right. A row read from disk is an undecoded wire value; `Peek()` sees the raw form, so a restart or a sub app on its maker's folder answered NoPrivateKey. `Value<T>()` is the typed open, the one a leaf uses. Pinned by `D49_AnAppMadeAgainOnItsFolder_ReadsItsKeyFromItsData`, red without it. Accept.

**1b. `Identity.Load` starts its one load atomically** (a cold `Task<Task<error?>>`, `CompareExchange` into `_load`, only the winner runs it). Right, and needed now that `Take` writes `_load` inside the identity code: `_load ??= From(context)` could replace what `Take` set. A `TaskCompletionSource` would read simpler, but the shape is equivalent. One nit: a failed load clears with `_load = null` unconditionally (`identity.cs:53`). If another flow's `Take` set a good `_load` meanwhile, the clear undoes it; the next read then loads again, which is harmless but wasted. Clear only if `_load` is still the failed task (`Interlocked.CompareExchange(ref _load, null, load)`). Non-blocking.

**2. An unloaded selected identity that reaches another app loads there and becomes that app's identity.** Real, and not reachable today: no production path hands the System's identity across apps now that `origin.Identity` is gone. Stage 3 makes it reachable: `run app` returns a sub app's result to its caller, and data flows unopened, so `return %MyIdentity%` from the sub app crosses unloaded, and the caller's first read (`%result.publicKey%`, `Get` with the caller's context) loads the caller's identity into it. Silently wrong. A signature is safe: `Key` loads the identity in its own app before signing (stage 6 holds it whole). The guard belongs where the object leaves its app, and the variables are that place: `%MyIdentity%` and `%Identity%` are the first askers of the System's identity, so they should answer it loaded. The variables are `DynamicData` with a sync `Func<context, data?>` (`data/this.cs:960-964`), so they can't load today. Not this stage: a stage 3 item, settled before `run app` returns values.

**3. A failed first create on a local run leaves the User holding an unsaved identity, marked loaded.** Accept, as 79 did: it happens only when the first write to `.data` fails, the System drops its own (77's door), and a User never signs (24), so the unsaved identity can't sign anything; it only answers comparisons until the next start.

**The rest of the diff (6 production files).** `origin.Identity` gone from the interface and both origins; resume's separate check of the current default is gone because the list holds it; the `Take` order (copy, then `_load`) is as 79 says. Nothing else.

## Comparison with the codeanalyzer's (v3, 4847c031e, read after this was pushed)

- **The same:** 1a and 1b right; the failed load's unconditional clear (my nit, its non-blocking 2); question 2 is real, unreachable today, and guarded at the variable read (`%MyIdentity%`, `%Identity%` answer a loaded identity), which needs the variable's compute to await.
- **Better in its:**
  - the clear also belongs in a `finally`: a `From` that throws leaves a faulted `_load` for ever;
  - `Identity.Take` on an identity that isn't the selected one overwrites a real identity's facts (no production path, but a test can); make it a no-op or a throw;
  - `Default.Take` and `Identity.Take` are one name for two acts;
  - **question 3:** I accepted that a failed first create leaves the User holding a never-saved identity. It shows why that's wrong: the System retries with a fresh object and makes a different identity, so `%Identity% is %MyIdentity%` is false for the rest of the run. A failed save changed no selection, so 77's door is the wrong one: the same object should go back to unloaded (facts reset), `System.Identity` left as it is, and both holders retry together.
- **Better in mine:** where question 2 must be settled: before stage 3's `run app` returns values, since that is the first path that crosses.
- **Lesson:** I judged question 3 by 77's rule ("whatever holds the old one keeps it") without asking whether a failed save is a change of selection at all. It isn't.
