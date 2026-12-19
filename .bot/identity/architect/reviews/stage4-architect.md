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
