# codeanalyzer v74 — 06b1f70bf (merged at 1e449c618): a write to a setting needs no read of a refused row

Verdict: **NEEDS WORK**. Security: no bypass of an *own* (identity) setting or of a typed `Get<T>`; but a refused setting is still shown as its defaults on three paths, a set persists this run's values into the new row, and `set it again` cannot repair the signing setting.

All probes: throwaway C# test over a store whose `setting.user` rows hold `{not json` (the refusal the pins use; deleted, tree clean).

## 1. Every C# read of a setting's members
- `Get<T>()` is the one door for ~45 production sites (list above in `grep "Setting.Get<"`: signing.Expiry/Hash, app.Name/Environment/Culture, build, llm, test, archive, screen, terminal, event, channel…). It throws the refusal, so each answers it, and a throw in the signing window or hash fails closed (probe: refused `signing.setting` → every `Get<signing>` and every Save throws).
- The hole is the object `Get(address)` / `Get(Type host)` now hands out on success: probe, `(llm.setting)whole.Peek()!.Model` = `gpt-5.4-nano` (the default), silently. No production C# takes a typed member from that object today (navigation goes through `Get(parent, key)`), so nothing reaches it by a typed read yet; but the object exists and the next reader to take it reads defaults.
- The writers read members directly too (see 2).
## 2. A plang read of the whole
**Shows the defaults.** `%!app.module.llm.setting%` written out: `{"cache":"use","endpoint":"https://api.openai.com/v1/chat/completions","model":"gpt-5.4-nano","enabled":true}`, no error; the same for a copy passed on (`set %y% = %!…setting%`, `%y%`). One option (`.model`) answers the refusal as an error object written out. `setting.save(Setting=%!app.module.llm.setting%)` on the refused whole **succeeds** and writes the defaults over the row (the Unread doc says it does). The Output walk and `Rows` read the tagged members directly, so neither asks `Unread`.
## 3. Shape
Three checks (`Get`, `IsTruthy`, `Get<T>`) and two silent holes (Output, Rows, typed members): a flag asked per reader (pattern 12) and a missing one in each reader that forgot. Yes, a refused setting is its own kind decided at the build (pattern 5). Not a subclass (a setting's members are typed per class): an item `setting.refused` holding the `Why` and the `Defaults` setting; `Get(parent,key)`, `IsTruthy`, `Output`, `Rows` answer `Why`; its `Set` is `Defaults`' set + the replacing save. `Get<T>` (the one door that needs the T) throws when the entry is refused. Then the setting object a reader holds is never a refused one, `Unread` as a property on every setting goes, and the typed read can't get defaults.
## 4. A sub app's or a task's set
- Sub app: pinned (`…OfAMaker_IsNeverReplacedByASubApp`), the new row goes to the sub's actor's table.
- Task: by reading, not probed. A child context's `Save` goes through `Keeper` to the actor's own scope: its actor's row, the same row its parent writes. A shared (maker's) row is not reached.
- Own settings: `Set` returns `Refusal` first: still denied.
## 5. Mutations (announced, reverted, clean)
- `IsTruthy` without the refusal: red `AnUnreadableSettingRow_ReadThroughAnOption_OrFromCSharp_IsTheRefusal`.
- `Get<T>` without the throw: the same test, red. One test pins both; neither of Output, Rows, a typed member or a passed-on copy has a pin.

## Findings by pattern
1. **Pattern 12 / one door (above).** Output/Rows/typed members/whole-save answer defaults for a refused setting.
2. **A run's values saved (new, probe).** `Set` on a refused row saves `Copy()` — defaults + the **run's values** + the option. A run-only value (`--llm.setting.endpoint=…`, a startup value) written before the set: the saved row read by a fresh app holds `endpoint=https://run-only.example/v1`. A set on a good row never writes the store; on a refused row it persists everything the run held for that setting (a key given on the command line goes to the table). Fork: the same step persists or not by the row's state. Fix: save the defaults + the option only (build the replacement from `Default(path)`, not from the cached build).
3. **The advice fails for signing (probe).** With `app.module.signing.setting` refused, `set %!app.module.signing.setting.hash% = …` answers SettingsUnreadable (the save signs with `Get<signing>`), and so does every other set. The error's "set it again" is false there; and for an actor's own setting (identity) it is false too (`Refusal` denies). The message promising a repair is the same text for every setting.
4. **Unread's doc says a step's save "writes over the row"; it also writes the defaults silently** (2). Either answer the refusal on a save of a refused whole, or say it in the debug channel as the set does (the set says, the save does not).
5. **Pins:** one test carries IsTruthy and Get<T>; add one per reader (Output of the whole, a copy passed on, `Rows`, a typed member off `Get(address)`), a set-with-a-run-value pin, a signing-refused pin.
