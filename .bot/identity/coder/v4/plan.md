# identity — coder v4: decisions 81–83 (84 dropped by 85)

## 81 — one answer for the app's identity
- `IIdentity.Default(context)` is the only thing that knows the app's identity.
- `%MyIdentity%` holds `Self` (`module/identity/type/self.cs`), a pointer with no field. Each door (Value, Get, Write, Order) asks the identity code in the asker's app. Rank 130, so it drives `is` from either side.
- `computed.Value` answers what its answer answers.
- `actor.Identity` and the roles hold an item: `role/system` answers `Self`, `role/user` answers none.
- The placeholder members on Identity are removed (selected ctor, Load, From, Take, Fact).
- sign, snapshot and the wire's sign-if-missing ask the identity code and hand the signer that identity.

## 82 — the identity row signs itself
- The identity code changes its own copy of the identity setting, with two new lists, never the served instance. A failed change leaves memory as it was.
- Rename makes a renamed Identity.
- New internal virtual `Signer` on the setting base, beside `IsOwn`. The base answers the identity code's Default; the identity setting answers its own first identity.
- `actor/setting.Save` signs each row with its setting's `Signer`, in View.Store, before `Store.Set`.

## 83 — the private key back on the identity
- `Identity.Secret` is `[Store, Sensitive]`, saved with the identity in its row. Making an identity is one save.
- Removed: `identity/key/setting`, `Keep`, the key-row lookup, `IIdentity.Key`, the Identity's loader.
- `Identity.Key(context)` (the item's virtual) answers the public key as text.
- Ed25519 signs with `Secret`; with none it answers NoPrivateKey.

## Found on the way (root causes)
- `module/identity/serializer/Reader.cs` listed the stored fields by hand and skipped `secret`. `secret` is added.
  It is kept, not removed, because the tag read (`reflection.Read`, store view) can't make `Created` (a CLR DateTimeOffset) from its stored string: a probe without the reader threw InvalidCast in `dict.Clr`.
- `DynamicData.Copy` dropped the signature it was handed, so a signed `%MyIdentity%` lost its layer and the wire wrote nothing, with success. It now passes it on through `Copy(signature)`.

## Tests
- Rewritten from 77/79/80/69: IdentityAnswersForItself, MyIdentityResolver, IdentityHandler, ActorIdentity, IdentityErrorPath, SubAppFullPass, SameRootSubApp, ChildSystem, the signing/snapshot helpers, ActorSettingsStore, IdentityKeyProvider, SensitivePropertyFilter.
- New:
  - set default is seen at once (MyIdentity, a local Identity, a variable set from MyIdentity); a signature keeps its signer
  - the pointer holds nothing
  - the identity row signed by itself, other rows by the app's identity
  - one row, and a failed save leaves no identity
  - a failed create/archive/setDefault/rename leaves things as they were
  - `.pr` guards: a saved variable is its name
- The core surface is re-pinned: `type app.module.identity.key.setting` removed (decision 83).
