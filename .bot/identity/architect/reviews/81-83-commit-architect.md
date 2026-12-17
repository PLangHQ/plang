# 81–83 (+85) at 9e9bfb3f2: the architect's own read

Read before the codeanalyzer's, to compare. Diff against 42f67bf86, 22 production files.

## Holds

- **81:** `Self` holds nothing; each door (Value, Get, Write, Order) asks the identity code; `computed.Value` answers what its answer answers; the roles and actor hold an item; the four `System.Identity = null` lines and the placeholder are gone. `Executor.cs:46` and `test/list/this.cs:187` copy the pointer.
- **82:** `Store` changes a copy with new lists (`Default.cs`), so a failed save leaves the served instance as it was; Rename makes a renamed Identity. `Signer` beside `IsOwn`; `Save` signs in View.Store before `Store.Set`.
- **83:** `Secret` is `[Store, Sensitive]` on the identity; the key setting, `Keep`, `IIdentity.Key` and the loader are gone; `Key(context)` answers the public key; Ed25519 answers NoPrivateKey without a secret.
- **85:** no `View.Build`.
- **`DynamicData.Copy`** (`data/this.cs:997`): the override dropped the signature its base honours. A behaviour fix inside data, no new member. Holds.

## Findings, by pattern

1. **Pattern 12, one door (the coder's OPEN 1).** "Find the identity code, ask `Default` as the System, open it" is written five times: `self.cs:17`, `sign.cs:34`, `this.Snapshot.cs:31`, `wire/kind/plang/this.cs:47`, `type/item/setting/this.cs:146`. The chain:
   1. Why five? Each needs a concrete `Identity` for `ISigning.Sign(sign, Identity)`.
   2. Why not pass the System's identity, the pointer, which answers exactly that? `Sign` takes an `Identity`, and the actor's identity is now an item (81), so each caller skips the pointer and asks the code again.
   3. Why is the identity a parameter apart from the `sign` action? It was written when the signer must "never look up where keys are kept" (69's key row). Since 83 the key is on the identity, so the identity is only "who signs", a fact of the signing.
   4. **Root:** "who signs" has no owner, so every caller answers it. The owner is the `sign` action: an internal slot like `View` (no step gives it), holding a Data. By default it holds the System's identity (the pointer); a setting's save hands its `Signer`. The signer (Ed25519) opens it once, as the leaf that needs the secret. The code is then asked in one place, `Self`.
2. **No statics.** `Self.Target` is `private static`. It goes with finding 1, as an instance member of the one door.
3. **Pattern 1, the hand reader (the coder's OPEN 2).** The coder's chain holds: reflection can't read back a CLR `DateTimeOffset`. One level up: the identity's members are CLR (`Name`, `PublicKey` strings, `Created` a DateTimeOffset), so its fields are listed by hand twice. The reader skipped `secret` (the bug the coder fixed), and `Default.Rename` copies `PublicKey`, `Created`, `Secret` by hand, the next field to drift. With `Created` a plang datetime, the identity reads itself back by its tags: the hand reader goes. A copy of an identity with a new name comes from its own clone, not a field list. A module-owned type in a file the branch touches (boy scout), so no core addition.
4. **The coder's OPEN 3, a signed `%MyIdentity%`.** The chain:
   1. A signed Data that holds `%MyIdentity%` is hashed as the identity written at signing (`Self.Write`).
   2. Sign's settle copies the variable (`DynamicData.Copy`), which computes `System.Identity`: the pointer, not the identity.
   3. After a `set default`, the same signed Data writes the new identity, so its bytes no longer match its signature, and the receiver's verify fails.
   4. **Root:** a signature fixes a value, while a pointer is a value that moves. 81 made a variable set from `%MyIdentity%` follow the default (Ingi's yes), but signing is a use, and a use takes what the pointer answers now. For Ingi: does signing settle the pointer to the identity it points at? I'd say yes, at the view's settle, so no signed Data holds a pointer.
5. **The coder's OPEN 4.** `ExportedIdentity_` and `GotIdentity_SavedToAPrFile` pass because a `.pr` keeps a variable by its name. Rename them to the guard shape and assert it, as the three new guards do. A test fix, no ruling.

## For Ingi

- The names: `Self` (the pointer), `Secret` (the private key member; he said "secret == sensitive" of an attribute, so a member named `Secret` may sit wrong too), `Signer` (the setting's virtual).
- Finding 1 (the `sign` action owns who signs) and finding 4 (signing settles the pointer) are design rulings.
- Finding 3 is a branch fix in a module-owned type.

## Comparison with the codeanalyzer's v4 (read after this was pushed)

- **The same:** five copies of one lookup (1); the hand reader's cause is `Created` as a CLR DateTimeOffset, and a plang datetime lets it go (3); a signed `%MyIdentity%` breaks after `set default`, and signing should take what the pointer answers now (4); the old save tests get the guard shape (5). The `DynamicData.Copy` fix holds.
- **Better in its:**
  - it proved 4 with a probe: sign, `setDefault`, verify gives "Data hash does not match signed hash", while a signed `%Now%` verifies. And it asks for a test of the `Copy` fix on its own: sign `%Now%`, verify;
  - `Default` asks as the System itself, so no caller spells `actor.list.System.Context`;
  - a check I missed: `Self.Value` fails the memory's `%MyIdentity%` Data; an error stamped there must not outlive a later ask that succeeds;
  - a step can't read the key by any name (probe);
  - the bench: root birth +4.4–4.9 ms, root request +4–6 ms, two runs, bytes and held memory flat.
- **Where we differ:**
  - **1:** it makes `Self.Target` internal and calls it from the other four. That keeps a static helper, and each caller still opens it. I'd go one level up: the `sign` action holds who signs, by default the System's identity (the pointer), and the signer opens it once.
  - **The bench:** it guesses `Default` building its in-use list per ask, and passes the rows as 81's cost. A birth should ask no identity at all (pattern 11). So before cutting a list or accepting rows, measure where the 5 ms at a root's birth go: if a birth now asks the identity, that's an eager ask, not a cost.
