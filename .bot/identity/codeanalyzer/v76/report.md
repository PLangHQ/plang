# codeanalyzer v76 — 2b2affc29: a refused setting is its setting, refused (no new type)

Verdict: **PASS** (tester next), one nit. Sweep on `identity`: 1 red (the baseline teaching file); Generator green.

## Golden
`git diff e7139d16b^ 2b2affc29 -- surface_golden.txt` is empty: the golden is exactly what it was before the refused kind; the type line is gone and nothing else moved.

## Probes (throwaway test over `{not json` rows, deleted, tree clean)
- whole read: `Peek()` is `refused`, path and type the llm setting's (`app.module.llm.setting`). `Get<T>`, an option, `IsTruthy`, a `Copy()` (MemberwiseClone keeps `Why`: `Copy().IsTruthy` and `Copy().Get(model)` both answer the refusal), written out in Out, Store and Debug views: all answer SettingsUnreadable. `Apply` answers UnknownSetting. v75's other rows (save/remove whole, a passed-on copy, Answer, run value, signing set again) stand: the pins in `AnUnreadableSettingRowIsNamedLoudlyTests` are green in the sweep.
- identity refused (tampered row): `Identity()`, `Get<identity.setting>` and an option read answer SettingUnsigned; a set answers PermissionDenied; `Get(address)` succeeds (the refusal answers at the read). The `IsOwn` check in `Setting()` now runs on a `refused` (it is a setting): no recursion, the unsigned/unverified refusal comes first.

## `Rows` and the other base members (your question)
`Rows` is **not** overridden: it is `public` non-virtual on the base. On a refused instance `Rows(context)` answers an empty list (count 0), `Options` empty, `Property(x)` null, `Paths` the class's address forms (a fact, not a value), and **`Enabled` true / `Disabled` false** (the base's default). None is the defaults' *values* (the refused instance is born over its own type, which declares no options), but `Enabled` is a silent "on" for a refused setting, and `Rows` a silent "no options", to a C# reader that casts `.Peek()` to `setting` and reads them.
Who reaches them: no production path. Grep of `.Rows(`, `.Enabled`, `.Options`, `.Paths` finds: `Options` only in `Build` over a *saved* row's instance; `Paths` over `Default(path)`; `Enabled` on the test node, debug and `call.setting` (the last through `Get<>`, which throws). Plang paths all go through `Get(parent, key)`, overridden, which answers `Why` before the base's `Rows` key is reached. So: no reach today, and the base members are the same silent answers a refused kind was made to remove. Fix when it matters: make `Enabled`/`Rows` answer through one virtual the refused overrides, or pin them; a note in the class doc says they are not reads.

## Deriving from `setting` — any other base member to the defaults unguarded
Walked: `Get` (overridden), `IsTruthy` (overridden), `Set` x2 (the string one overridden; the whole-dict `Set(object, context)` is `internal` and called only through the path's Set, which reaches the overridden one), `Write` (IWriter and jsonl overridden; no other writer overload reaches the options: Out/Store/Debug probed), `Apply`/`Copy`/`Property`/`Options`/`Rows`/`Enabled`/`Disabled`/`Paths` (above), `Refusal` (null: not an own class's `[Own]`: the refused `identity` is denied by `Defaults.Set` as before), `Signer`/`Hashed`/`IsOwn` (base: null/null/app identities; `IsOwn` runs only for an own address, whose own refusal comes first). Nothing reaches the defaults' values.
