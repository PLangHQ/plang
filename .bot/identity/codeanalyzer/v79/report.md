# codeanalyzer v79 — identity a15f3e82c: 7deb45292, 0b44502e0, 243549677, a15f3e82c

Verdict: **NEEDS WORK** (small, one test). Reviewed from the commits (`git show`/`git diff`): the working tree is held by the bench agent, so I did not run the sweep or mutations this round.

## Golden
`git diff 2b2affc29 a15f3e82c -- PLang.Tests/Wire/App/Surface/surface_golden.txt` is empty; the new members are `internal` (`Readable`, `Names`, `IsOption`, `Unknown`).

## A refusal that runs after a write (the 243549677 pattern), across settings
Every `Set` of a setting walked:
- `setting.Set` (base): `Refusal` → unknown-option check → value checked on a `Copy()` → `Write`. Refusal first.
- `setting.module.Set`: `Refusal` first now (the fix); an own option goes on to `base.Set`, which refuses first again.
- `setting.action.Set`: no `Refusal`; an action's settings are never `[Own]` (the run value of an action option such as `identity.get.setting.name` is that action's default, not the actor's row).
- `refused.Set`: `Defaults.Set` (Refusal first) writes the option as a run value, then `Save`; if the `Save` fails (e.g. the signing row is refused too) the answer is the failure but the run value stays written. Harmless today (a refused setting reads `Why`, never the run value), a nit: the order is write then save.
- whole `Set(object, context)`: each option goes through `Set` on a let-go child first; an own setting is refused at the first option. An own setting set to `{}` answers success writing nothing.
- Other writers: `Setting.Set` in `test/this.cs:190` (system's call timing), `Save`/`Remove` actions (Refusal first). Nothing else writes a run value or a row.
None found.

## 7deb45292 (`Readable`)
`Enabled`'s getter goes through the virtual and `Rows` reads `Readable`; the refused throws `Why`. A `[Out, Store]` property whose getter throws on one instance is fail-closed; any reflection walker over a refused instance now throws instead of reading the default. Fine. Nit: the getter reads `Readable._enabled`, another instance's private field, correct since the base returns `this`.

## 243549677 (decision 164)
`Unknown` is one door; `Names` and `IsOption` are two virtuals answering one question ("which options does it take beside its class's"), `IsOption` could be `Names(...)` less the class's; the module computes `Actions(context)` twice per ask. Nit. The refusal fix in `module.Set` is right.

## a15f3e82c (decision 165)
`on.cache` builds `"step:" + key` once, used by lookup and store; the coder's correction of my attack stands (once the nonce is present the lookup hits and stores nothing); both real orders are pinned. Nit: a named key and a step's default key share `step:`; a named key equal to another step's `<goal path>:<index>` is that step's entry (as before the prefix).

## 0b44502e0 — the dropped pin rests on a false premise
The commit drops `ExpiredEntries_AfterTheScan_AreLetGo` "the bench's held memory after 3,000 requests guards that claim". `Tools/Bench` has no cache path (grep for cache/nonce finds the signing mock only): the request app stores no entries, so nothing in the bench or the C# sweep guards that expired entries are let go. A regression (a SizeLimit that never evicts, a scan that never starts) would hold every nonce forever, unnoticed. Fix: give it a guard that does not wait for a minute (a real cache setting for the scan, or a bench request that caches distinct short-lived keys) or say it is unguarded.
Other pins: 8 s nonce hold (margins ~6 s / ~2 s: fine); EventSource pin by names: right.

## The flake: `Content_OutOfRoot_DeniedAnswer_DoesNotReadFile` → `SettingForeign` once in four
Not two apps sharing one store. Memory stores are born with a guid name each (`store-<guid>` in `store/sqlite/this.cs`), so no two apps share an in-memory database, and an own class is read from its actor's row alone (`Saved`: `if (s._actor != null && Own(path)) return null`): no walk to the Parent's row. `SettingForeign` is raised where an own row's signature is not one of the app's identities (`setting.IsOwn`), so one app saw a row signed by a key other than the identity it holds now. The likely cause is within the one app (`Parent.App(root).Testing()`: the mock signing registered after something already made or read the access/identity row under the real key, or the reverse), a fixture-ordering race, not a sharing in production. Unverified: I will loop the test 30 times once the tree is free and report the key and the signer.
