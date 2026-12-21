# codeanalyzer v85 — flake loop and the NRE hunt, closed

Flake loop, `identity-immutable` 7794c35ba (merge 86d6a1d2a changes no PLang/ file against it), niced, load per run in the scratchpad `loop.out`:
IdentityHandlerTests x30, PermissionCheckTests x30, VariableEventsTests x15: 0 failures. Modules full x8: 1 failure each,
`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (known). Load 7.5-52.

NRE (`SqliteConnection.Deactivate`, SettingsError, once in 4 Modules runs at 6f59d9b13): **closed as unreproduced.** Loaded dll is the
net8.0 build of Microsoft.Data.Sqlite 10.0.13 (sha256 9f1fe804…); by its decompiled code `Deactivate` cannot throw an NRE here (no
collation/function/aggregate/extension registered). The run's log held no second oddity. Architect's explanation: native heap
corruption can surface as a managed NRE in unrelated code (the earlier segfault was a native double delete on the finalizer thread).
Correction to that explanation's timing: 0be6e65c7 (the cache move) IS an ancestor of 6f59d9b13 (checked with merge-base), so the one
hit came AFTER the fix, not before. The explanation stays unproven. Re-open if it recurs: the printed lines and the assembly hash.
No Pooling=false mutation was run (nothing to compare it with).
