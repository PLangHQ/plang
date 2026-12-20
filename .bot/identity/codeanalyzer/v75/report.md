# codeanalyzer v75 — e7139d16b (merged at f5ed8d79c): a refused setting is its own kind

Verdict: **PASS** (tester next). Sweep: 1 red (the baseline teaching file); Generator green; surface golden green with the architect's ruling on `setting.refused` (the later non-scanned commit is not counted).

## Probes (throwaway C# test over `{not json` rows, deleted, tree clean) — all answer the refusal
| reader | v74 | now |
|---|---|---|
| whole read, typed cast | defaults, silently | `InvalidCastException` (the item is a `refused`, no typed object exists) |
| whole written out | defaults | REFUSAL SettingsUnreadable |
| a copy passed on, whole | defaults | REFUSAL |
| one option, written out / copy | error object | the error (same) |
| `IsTruthy` | throws | throws |
| `Get<T>` | throws | throws |
| `setting.save` of the whole | **succeeded**, defaults written | SettingsUnreadable |
| `setting.remove` of the whole | succeeded | SettingsUnreadable (the removal path is a set again) |
| `Answer`, the action-option seam | not listed | SettingsUnreadable (module row refused; action-row slot pinned) |
| a run value, then a set on a refused row | **persisted** (`endpoint=https://run-only…`) | not persisted: fresh app reads `endpoint` at its default |
| a refused `signing.setting`, set its `hash` | SettingsUnreadable (chicken-and-egg) | set again, success; the llm row set again after it too |
| a refused identity row | (the text promised a set) | user and system `set %!app.module.identity.setting.archived%` = PermissionDenied; the row stays unchanged (`{not json`); save/remove = SettingUnsigned; recovery text names the operator and the store file |
Note: `%!app.module.identity.setting.name%` (no such option) answers success on a good *and* refused row: an unknown option under a settings path is a run value, as for any class, so not this change's.

## Mutations (announced, reverted, tree clean)
- `refused.Write(IWriter)` answers nothing: red `AnUnreadableSettingRow_WrittenOutWhole_OrPassedOn_IsTheRefusal`.
- `Answer`'s `if (saved is { Success: false }) return saved;` removed: red `AnUnreadableActionRow_ItsSlot_IsTheRefusal`.
Each reader has its own pin now (v74 finding 5 closed).

## Pattern 5 (a kind decided at the build) and 12 (one answer), touched files whole
- 5: yes. `Build` returns the `refused` item once; no flag, no `Unread`; the object a reader holds is never a refused one. `Defaults` held on the item makes the write start clean (the run's values can't reach the new row).
- 12: reads answer on the element (`Get`, `IsTruthy`, `Rows`, `Write` x2, `Set`), nothing asks a state. Remaining type tests, all at doors that must name T: `Get<T>`'s `is refused` (the one door needing the T), `Setting()`'s `setting is @this own` for `IsOwn`, `setting.Create`'s `raw is refused`. Nit: the last is an `is X` inside an answer about the item it's handed; the refused item could decline its own conversion (a virtual) and `Create` needs no `is`. Not blocking.
- The `Recovery(address)` deviation: not a second answer. It is the one place the owner-by-address text is made, where the Error is born and `Own(address)` already is asked; the item holds the finished error. One source, one text per owner.
- `Hashed` (internal virtual, null by default, signing overrides): a choice that belongs to the element, no branch. `Identity.Sign(…, hash = null)`: the optional is the same choice by a parameter; fine.
- `refused.Set`: `Defaults.Set` first (checks, denies own), then `Defaults.With` + save: correct order; a key that is no option of the class saves nothing and answers itself.
- Nit: `refused.Write(kind.jsonl.Writer)` and `Write(IWriter)` repeat one throw: fine (the writers' overload set).
