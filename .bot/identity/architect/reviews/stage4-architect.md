# Stage 4 — my own read of 432c53ba6, before the codeanalyzer's

Read independently, to compare with its review.

1. **Pattern 11 (lazy):** `actor.Permission { get; } = new();` (`actor/this.cs`) is made at every actor's birth; it was lazy. The class holds no state, but it's still made before anyone asks. The one caller is `build/this.cs:60`.
2. **Pattern 12 / no statics / `.Absolute` rule:** `access.Key(path, verb)` is a static on the access, reading `path.Absolute` outside `app.type.path.**`. The key is the place's identity plus a verb. Who answers "the place's identity as a name"? The path. The coder says no IO reads it.
3. **Stored twice (nit):** `exact.Rows`/`glob.Rows` const beside `Table => Rows`. Two names for one table; the const exists because the check needs the table before it has an access.
4. **Stale doc:** `actor/permission/this.cs` says the consent door is asked for "an identity made or changed". Since 101 the identity actions ask no consent; build is the only caller.
5. **Fork (judge):** `sqlite GetAll` answers an unreadable row as `loaded.Copy(key)` and a read one as it is. The settings read needs the unreadable row's address, and its key is its path. Could the store's read hand the error born under the key, with no copy?
6. **ToString (pattern 8):** `access.Create` reads `identity`/`path` through `.ToString()` and verbs through `Enum.TryParse(entry.Peek()?.ToString())`; an unknown verb is dropped silently (narrower, not wider, so not a security hole).
7. **Opened by cast:** `list.Check` casts `(Identity)(await mine.Value())!`; `actor.Identity(context)` answers an untyped Data.
8. **Security:** the setting table name comes from `_actor.Name.ToLowerInvariant()`, and sqlite strips non-letters. Can two actor names land on one table?

## Compared with the codeanalyzer's v36 (e7a132a23)

| Its finding | Mine | Ruling |
|---|---|---|
| 1 BLOCKER: the stores folder is grantable (an access signed by the app's own System opens `.data/**`) | — | Not a blocker: decision 71 (Ingi's yes) sends a stores read to `access.check`, and the user is asked; a yes gives it. The fix it proposes (refuse the stores whatever the rows say) reverses 71, so it's Ingi's, not mine. Asked, Ingi kept 71: "yes it's fine". Required: pins replacing the deleted ones (a stores place with no access is PermissionDenied: exact, `..`, `.DATA`, a link into it; plang's own stores still open theirs) |
| 2 who may run `give` | — | Stage 5's decision; carried into its brief |
| 3 forged/stranger/other-app rows don't count | — | Holds |
| 4 table names collide (`setting.a-b` = `setting.ab`; actor `s` lands on `settings`) | 8 | Fix at the cause: the store renames a table's name (strips, lower-cases, empty → `default_table`). By 120's rule it keeps the name as given, quoted; an empty name is refused |
| 5 121's unreadable row named by its key isn't a fork | 5 | Agreed; Copy of a failed Data is a nit, left |
| 6 `access.Key` reads `.Absolute`: belongs on the path, a core addition | 2 | Parked: a proposal to Ingi, harmless until then |
| 7 golden matches 117/118/121 | — | Holds |
| — | 1 `actor.Permission` made at birth | Fix: lazy again (pattern 11) |
| — | 4 stale doc on the consent door | Fix |
| — | 6 `access.Create` reads through `.ToString()`/`Enum.TryParse` | Fix: each field read as its plang type |
| — | 3, 7 | Nits, left |
