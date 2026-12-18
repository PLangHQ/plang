# codeanalyzer v22 — dbcefe753 (107: the `line` value; start born from it)

Verdict: **NEEDS WORK** (small).

Pattern 5/9 (a value reads itself; a compound name is a dot path), 12 (one answer), 8 (the value answers).

## Checks asked
- One reader: yes. The old reader is gone from start.cs (`Json`, `Value`, `IsProperty`, `IsSettingPath`, `Key`, the loop); `start` reads `line.Goal`, `line.Setting`, `line.Variable`. Left in start.cs: `Refused` (and the mode-word split, planned).
- Refusals unchanged: same three messages, same `ArgumentRefused`; `StartRefusalTests` (second goal, setting as goal, mode word, case-twice) green untouched except the constructor call.
- Sweep: Modules baseline red only, all others green; `plang --test` 324 / 323 / 0 / 1 skipped. Deletion: the `build` alias is covered by the new `TheLine_KnowsNoMode_EachFlagIsAPath` (`["build", ...]` → `build` in Setting).

## Findings
1. **No statics: `line` has three** (`module/line/this.cs:91,95,100`): `IsProperty(word)`, `IsSettingPath(word)`, `Refused(why)`, plus the nested `Key` comparer. Each is a stray helper: `IsProperty`/`IsSettingPath` are questions about a word, `Refused` is a constructor of an error. Same shape was Ingi's "no statics except constants". A `word` value (a line's word that answers `IsProperty`, `IsSettingPath`) or at least instance-private locals beside `Json`/`Value` would do; `Key` (case-twice) is "the name as written, by its name in any case": the dict's own case-insensitive key, not a hand comparer, if a line's `Setting`/`Variable` dicts were case-insensitive and answered the clash.
2. **Two `Refused`** (`line/this.cs:100` and `start.cs:173`), same body, `ArgumentRefused`: one door for the error, on the line (start calls `line`'s, or the error type has the factory). Stored twice.
3. **Opened box in start.cs** (the `store.Mode` loop): `(item)line.Setting.Get(name, context)!.Peek()!` opens each carrier into a value to hand to `Word(...)`. It is the planned 108 split, but the cast and `Peek` are new here; pass the `Data` whole to `Word` (it reads `value is dict` / `is bool` once, at the last moment).
4. Pass 2 (comment): `line` summary/`Setting` doc fine; the `start` doc says "a mode word's (`--debug`) on or off" while the line "knows no mode": say that start splits them until 108, as present fact. Not a history comment.
5. Value layer: the line holds `Setting` and `Variable` as plain `dict` built with `new(types[...])` and writes by `Set(name, value)`: a path (`debug.setting.goal`) is a key written whole, not a path through a member. That is 107's next piece (a write at each path); noted so a later reader doesn't take the dict keys for paths already resolved.
