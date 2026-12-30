# encryption stage 1: review at 53d2a79ed (from 06dd1c95d)

**Verdict: FAIL.** Two small fixes on the key's way in (1, 2). Nothing saved has to change shape.

**Since the reviewed commit** (up to 63045c824, read as a diff, not re-run): the lock now binds the pair's kind and public half and wipes the plain bytes, an identity that arrives has an empty name, and a785a3cac is taken back. The wipe runs after both secrets are written out, so it is safe with `none`. The lines behind findings 1 to 7 are unchanged; 8 too.

## The two questions

**Identity: as before?** Yes. The members that moved to `module/setting/named` do what they did. 111 of 112 identity tests pass; the red one (`AnIdentity_InText_IsItsPublicKey_InJson_ItsNameAndKey`) is one of the five. Differences: a name from outside is dropped (the branch's purpose), and every ask now reads the rows (finding 4). An arrived identity record `{}` is accepted with an empty key, on the parent too.

**A key half made?** No.
- Two first asks: one gate, and the second finds what the first made (`named/code/this.cs:100-105`; `FirstAsksAtOnce_MakeOneDefault`).
- A failed save: the change is on a copy, and the served setting takes it only after the store write (`actor/setting/this.cs:256-259`). Read, not probed.
- A lock that answers an error: nothing is added (`ALockThatCantClose_…`). One that throws: nothing is added, the gate is released.

## Findings

1. **One concept, one birth: a record with no public half is a key.** `module/crypto/type/encryption/key/this.cs`, `Create` (dict arm) and `Read`. Probed: `{}`, `{"public": "AAAA"}` and an arrived `{"name": "work"}` each give a key with no name and no public half, `Success`. `Identity.Create` refuses such a record (`record.Has("publicKey")`). Stage 2 reads "no key" as "the default": a friend's record with a wrong field must not end there. Decline it, on both the birth and the reader.
2. **A reader never answers another type / rule 17: a text that arrives names one of the app's keys.** `key/serializer/Reader.cs` sends a non-record to `Record`, and `Create` takes a text as a name (`key/this.cs`, the text arm). Probed: an arrived `{"type":{"name":"encryption.key"},"value":"work"}` in `View.Out` is a key named `work`. A name from outside is taken. In stage 2 `encrypt … for %friendKey%` would then close with the app's own `work`. A text as a name belongs to the app's own (`.pr`, a step's variable), not to what arrived; the coder checks that `with key 'work'` still reads from a `.pr` after the change.
3. **One question, one answer: with the only default force-archived, there is never a default again.** `named/code/this.cs:104`. `InUse` is empty, `First` makes one named `default`, `Add` refuses the taken name. Probed for keys and identities: `get` answers `DuplicateName: … 'default' already exists`. For identities the app then can't sign. Older than the branch for identity (the parent's `IIdentity.Default` did the same `Add`); the file is touched now. What force on the last one should do is a decision (refuse it, or make the new default under a free name).
4. **The first asker loads it: nothing holds `Load`, and it costs on every signature.** `named/code/this.cs:113-114`. Deleted, 199 tests stay green (KeyTests 52 and 10, the identity and encryption namespaces), so neither the read nor its error answer is held. An identity ask allocates 2,552 bytes against 1,720 on the parent (10,000 asks, both trees), and every signature asks. Give it a test (a row that doesn't read) and read without the two iterators, or once per setting instance.
5. **Locked core: one public attribute added.** `module/code/NamedAttribute.cs:8`, with `Table.Choose` and the `ProviderHasNoDefault` refusal in `module/code/this.cs`. Decision 20 names three core things and this isn't one; the surface golden doesn't list it. If `app.module.code` counts as the module registry, it needs Ingi's yes. Nothing else added to a locked surface: the formal reader's change is two private regexes, `actor/setting` and `type/item/setting` are wording.
6. **Creative name (minor).** `named/this.cs`: `InUse` / `NotInUse`. The second is `Archived`, the name the concept already has, on both classes' own property.
7. **Naming (minor).** `key/code/IEncryption.cs:7`: the code behind the *key* actions, while `encryption` is the encrypted value's type in stage 2.
8. **For stage 2 or 3 (nit).** `key/this.cs`, `PublicKey`: not normalised as `Identity.PublicKey` is, so one key written in the other base64 alphabet is unequal.

Formal reader's type word: clean. Mutation: with the `[Named]` guard taken out of `Choose`, `ALock_IsNeverSetAsADefault` and `ALockAskedForWithoutAName_IsNone` go red.

## Bench

Codeanalyzer box, A B A B, load 2.0 to 2.8, rows in `Tools/Bench/record.md`.

| | parent 06dd1c95d | 53d2a79ed | difference | band |
|---|---|---|---|---|
| Sub app birth | 35 KB | 35 KB | 0 | ±2 |
| Root birth | 2019, 2023 KB | 2048, 2051 KB | +28 KB | ±25 |
| Sub request | 168, 168 KB | 173, 173 KB | +5 KB | ±3 |
| Root request | 3101, 3099 KB | 3153, 3150 KB | +51 KB | ±3 |
| Held | 2.0 → 1.9 | 2.0 | flat | |

Times move inside their noise. By parts (one run of the stage 0 commit 0be5e5893, bytes only): the seven `key` actions and `encrypt`/`decrypt`'s new options are +22 KB of root birth and +35 KB of root request; stage 1's types, settings and lock are +7 and +17. A root app registers every module's actions at birth, so this is the price of decision 12's module. Not blocking. The sub request's +5 KB I did not split further than +2 (stage 0) and +3 (stage 1).

**The new setting.** `crypto.setting` is read in one place, `key/code/Default.cs:60`, when a key is made: the first `key.create`, or the first `get` with no default. Never at birth or start. It is read from the asker, so the app's default key takes the lock of whoever asks first. The `ILock` and `IEncryption` providers are made at their first ask.

## Tests run

KeyTests 52 and 10, encryption namespace 35, identity 112 (1 red, listed), crypto 58, LockTests 4, plus FormalReaderTests, SurfaceTests, EveryTypeTests. No full run, no `plang --test`.
