# identity — coder summary

**Version:** v13. Stage 9: a path owns its permission (decisions 126, 129). The order is 4 (done), 9, 5, 10.

## What this is
The gate's "may this app do this here" outside its kind's own rules (own folder, os folder, stores) was an `access` value: `{identity, path, verbs, session}` with kinds exact/glob. Ingi's idea (126): the path owns its permission. A given permission is the path's Data carrying a `permission` property, `{identity, verbs}` (`%x!permission%`), signed by the giver. The path's value stays its text. Only the app a place is in signs for it (129): a step's permission for `//etc` counts for nothing.

## What was done
- **Module** `PLang/app/module/permission/` (was `access/`):
  - `give.cs` sets `Properties["permission"]` on the handed path's Data. It signs through the signer (`[Code] ISigning`) in the Store view, the view the row is kept and re-hashed in; a composed `sign` drops its `View`.
  - `check.cs` → `IPermission` / `code/Default.cs`.
  - Keep: one row per verb, key `<verb>!<path.Relative(context)>`, in table `permission.exact`, or `permission.glob` when the path holds a wildcard. A Data with no signature of its own is refused (`PermissionUnsigned`): the keeper never signs it.
  - Check: a row counts when all of these hold:
    - its own signature verifies;
    - its signer is `App(place)`'s System;
    - `permission.Allows(identity, verb)`;
    - `path.Covers(place)`;
    - it is not expired.
- **Type** `module/permission/type/permission/this.cs`: `{identity, verbs}`, its own `Write`/`Create`. It has no `[PlangType]` yet: the terminal owns a plang `permission` (`{path, verbs}`) and Ingi is deciding how the two meet.
- **Path**: internal `Covers(other)` (glob match, else equal) in `type/item/path/this.cs`. The gate (`this.Authorize.cs`) composes `permission.check`.
- **Gone**: the `access` type, `exact`/`glob`, `access.list`, `Session`/`SessionAccessNotSaved`, and `os/system/type/access/`.
- **Data fix (ruled option 1)**: a non-leaf property is written as its own `@schema` data layer (`wire/kind/plang/writer.cs`). `Properties.Read` reads an object whose first key is `@schema` through that schema's reader and holds the Data, which `Value()` opens. Any other object is a dict, as before. `@schema` is a reserved dict key, so no dict reads as a layer. `variable/set.cs` opens such a Data when it carries properties to a forced-type value (it was a private static helper, now inlined at its one caller).
- **Teaching**: `os/system/modules/permission/*.md` reworded. `pick_golden.json` re-pinned (only the access → permission lines move).
- **Surface** re-pinned under 126/129. Removed: `type access`, `action access.check`, `action access.give` (with `Session`). Added: `type app.module.permission.type.permission` (its namespace name until the terminal ruling), `action permission.check`, and `action permission.give` with no `Session`.
- **Tests**:
  - `PermissionCheckTests` (17): the access scenarios rewritten, plus:
    - a permission from another app for its own place never counts on ours;
    - a step's `//etc` counts for nothing;
    - a permission under an enclosing signature is refused and counts for nothing;
    - `%x!permission%` read back is a permission.
  - `PropertyLayerTests` (5): dict, list and typed properties round-trip; a non-leaf is written as a layer; an object with no schema is a dict.
  - Covers pins moved onto the path (`AbsoluteCanonicalFormTests`, `NoSwallowedValueErrorsTests`).
- **Goals**: moved to `test/plan/identity/module/permission/CheckPermission.test.goal`, reworded. They wait on the builder bot (`builder-handoff.md`).

## What's next
- The terminal question (Ingi): merge, or rename the terminal's type. Then `[PlangType("permission")]` goes on the module's type.
- The builder bot rebuilds the moved goal (it is stale until then).
- Stage 5, then stage 10.

## Code example
```csharp
var given = Context.Ok<path>(path);
given.Properties["permission"] = new permission(identity, verbs, Context.App.type.list[typeof(permission)]);
return await Signing.Sign(new signing.sign(Context) { Data = given, Expires = Expires, View = View.Store });
```
