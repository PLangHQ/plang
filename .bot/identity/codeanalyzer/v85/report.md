# codeanalyzer v85 — flake loop and the NRE hunt, closed

Flake loop, `identity-immutable` 7794c35ba (merge 86d6a1d2a changes no PLang/ file against it), niced, load per run in the scratchpad `loop.out`:
IdentityHandlerTests x30, PermissionCheckTests x30, VariableEventsTests x15: 0 failures. Modules full x8: 1 failure each,
`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (known). Load 7.5-52.

NRE (`SqliteConnection.Deactivate`, SettingsError, once in 4 Modules runs): closed, unreproduced in 76 runs since. The run that caught
it was on the tree that became 6f59d9b13, and 0be6e65c7 (the cache move) is an ancestor of 6f59d9b13 (git merge-base), so that
catch already had the fix. The loaded assembly was the net8.0 build of Microsoft.Data.Sqlite 10.0.13 (sha256 9f1fe804…). Re-open if it
recurs, with the printed lines and the assembly hash.
