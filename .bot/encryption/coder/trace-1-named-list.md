# Trace 1: one class for the app's identities and its keys

Read at 1ecad2903. Reading only, nothing run.

**Answer:** yes, without a core type and without a copy. An abstract generic setting under `app/module` holds the named list; `identity`'s setting and `key`'s derive from it. The provider's half (one change at a time, on a copy, one save) is as long again and needs the same treatment. Nothing is added to the locked core.

## The members as they are

`module/identity/setting/this.cs`

| Asks only for a name, an equality and a word for errors | Is identity's alone |
|---|---|
| `Default`, `Get(name)`, `Get(identity)`, `IsInUse`, `IsArchived`, `Objection`, `Add`, `Archive`, `Unarchive`, `Rename`, `Match`, `Of`, `Missing`, `Duplicate` | `List` (answers `identity.type.list`), `Signer`, `IsOwn` |

Three of the shared ones name identity today: `Rename` makes `new Identity(match, name)`, and `Missing`, `Duplicate` and `Objection` say "Identity" or "identity" in their message.

`module/identity/code/Default.cs`

| The same for a key | Identity's alone |
|---|---|
| `Setting(context)`, both `Change`, the gate (`_make`, `_inside`), `Named`, and the bodies of `Archive`, `Unarchive`, `SetDefault`, `Rename` | `Make`, `Create`'s `Provider`, `Export`, `List` |

`IIdentity.Default` (answer the default, make it once when there is none) is the same shape with another `Make`.

## What would change

1. **A setting that holds named things** (NEW, abstract, `T` an item): everything in the first column, moved. Suggested place `app/module/setting/name/this.cs` (`app.module.setting.name.@this<T>`); the name is yours to say.
   - What it asks of `T`: its `Name`, its own `Equals`, and itself under another name. An interface beside the base (NEW) says the first and the last. `Identity` implements it with the constructor it has.
   - What it asks of the setting: its two lists and its word for errors, three protected abstract members.
2. **`identity`'s setting** keeps `[Own]`, `Identity`, `Archived`, `List`, `Signer`, `IsOwn`.
3. **`key`'s setting** (NEW, `module/key/setting/this.cs`): `[Own]`, `Key`, `Archived`, its word. It has no `Signer` and no `IsOwn` of its own: the base answers are right for it (the app's identity signs the row; `IsOwn` asks the identities).
4. **The provider's half**: an abstract base for the code that changes such a setting, with the second table's first column. `identity`'s `Default` derives from it; so does the code behind the `key` actions. The gate stays on the instance, one per app, as today.

## What I checked, since it could have broken

- **The options stay on each class, not on the base.** A saved row holds `identity` and `archived` by those names, and the options are read off each class in the chain (`type/list/Code.cs`, `Declared`). With them where they are, an identity row written before this still reads.
- **`[Own]` stands on each class.** It isn't inherited (`Own.cs:8`), so a key setting without it would let a step write it. That needs a test of its own.
- **The path** comes from the class itself (`Facts(GetType()).Path`), so a generic base in another folder changes nothing: `app.module.key.setting`.
- **Two gates, one order.** A key's save signs its row, which may make the app's first identity, inside identity's gate. An identity change never asks for a key, so the two can't wait on each other. Stage 2 must keep it so: writing the identity row must never ask for a key.

## Locked core

No member added. Two texts in it are wrong once a second own setting exists, and I would change the words only:

- `type/item/setting/this.cs`, `Refusal`: "an identity changes through the identity actions"
- `actor/setting/this.cs`, `Recovery`: "An app's own identity can't be replaced by a step"

Without that, a step that writes `%!key.setting%` is refused, rightly, and told about identities.
