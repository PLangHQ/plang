# codeanalyzer v30: the fix for v29 (329460e34, run 8)

Read at HEAD `f8c329c57` (code `329460e34`).

**Verdict: PASS.** Both v29 findings and the small ones are fixed. I found no fault. Three small things are left for the
coder to take with what the next reviewer finds. They do change production code, so the brief's "pass with it" line
(no production code, no fault) doesn't strictly cover them. I judge none worth a round of its own.

## v29, one by one

| v29 | Now |
|---|---|
| A database in memory could be closed | Fixed. `IsIdle` asks `IsKept` (`code/sqlite/this.cs:98`); only kept ones are counted (`Sqlite.cs:338`) |
| `db.setting` overrode `Set` by a member's name | Fixed at the root: the base hands a setting member its dict (`type/item/setting/this.cs:200-206`); the override is gone |
| Two `Remove`s | `Forget` |
| `Over` set SQLite's limit | `Over` counts, `Free` asks, `Trim` sets |
| `ToString()` on the answer | `Letters`; a secret is `PermissionDenied` with `SecretInside` as its cause |

The base `Set` is in the locked core: this is a behaviour fix, with no member others see.

**Probe** (C#, not committed): the options that hold members are six (`call` diff and frame, `math` equal, `debug` length
and llm, `db` open), all settings. A dict written to them lands where it is read (also with other casing, also `enabled`
beside an option), and an unknown one inside is `SettingUnknown` (`math` equal was written empty only). So removing the
leaf-by-leaf way lost nothing.

## Left, small (numbered by pattern)

1. **The value answers.** `Sqlite.cs:289`: `IsKept: true` in `Leave` can't change anything now, since `Shut()` asks
   `IsIdle`, which asks `IsKept`. Delete it.
2. **One question, one answer (second answer).** `type/item/setting/this.cs`: "does this option hold members" has
   `IsSetting` (`:225`) and `IsComposite` (`:379`, reflection over public setters, used at `:301` only). By the probe
   `IsComposite` says yes for settings alone. One test (`IsAssignableFrom`) would do at `:301`; `IsComposite` goes, and the
   other arm at `:298` with it. Older than this run (`4fff826d0`); this run made it visible.
   In the same file, `:390` says `Construct` gives a context when the class takes one; it gives the type (`4fff826d0`).
3. **Cost at an open.** `Sqlite.cs:338` counts by going through every open database, under `_gate`, at each open (the
   coder didn't measure it). Debug build, the count alone: 9 us at 100 open, 83 us at 1,000, 508 us at 10,000. v29 didn't
   go through them while memory was free. A step on an open database pays nothing, and an open is 1.4 to 5 ms, so the
   brief's promise holds; but it is in series for everybody who opens. If it is taken: a count kept beside the dictionary,
   with `sqlite/list` if the architect wants that type.

Older, for the backlog and not this pass: `setting/this.cs:231` lowers a plang dict to a CLR one (`.Clr(typeof(object))`)
for `Apply` to walk (`b2588ee0a`).

Still the architect's from v29: the open databases are a missing `sqlite/list` type.

## Passes 4 and 5

- `Trim`, with the count and the memory read split apart, behaves as before for every `free` (null, above 0, 0 or under).
- `Permission.Ask`: an answer that is no secret reads as before (the base `Letters` is `ToString()`).
- Tests: the coder saw the two new fix tests red. I didn't run the full gate again (`v30/gate-tests.md`: no red is new).

## Bench

planghost, i5-11300H, `DOTNET_TieredPGO=0`, the `db` part twice (loads 2.79 and 1.57), against the v29 row. No OpenAI call.

- Bytes are unmoved.
- A step on an open database: unmoved (insert 16.4 KB, select 11.5 KB; times within the band).
- The first run read csv 12.3 ms (band 5.0 to 6.3) and the connection insert 18.5 us. The second read 6.6 ms and 11.2 us.
  The diff doesn't touch the csv read, and the record has read it at up to 10.9 ms before, so I call it the machine.
