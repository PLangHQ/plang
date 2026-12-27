# schema — codeanalyzer

**Version:** v7 (stage 2: parts 2 and 3, decisions 81 to 92; code at dca1d2d7c)

**State:** **FAIL**. `v7/report.md`. Earlier: v4 (review), v5 (mutations), v6 (54 to 79).

## What this is
A type can say what is in a value: `set %data% = %data% as createUser.schema.json` checks it and makes it one. Stage 2
lets schemas name each other (`$ref`, `allOf`) and choose (`anyOf`, `oneOf`, `not`, `if`).

## Open
- Two parts that apply to one value: the later one's nested object replaces the earlier's, and sent fields are lost
  (`schema/make/this.cs`, `With`).
- `Fit`'s answers are keyed on value objects; a C# dictionary makes a new one at each read, so `anyOf` over it is
  exponential.
- 94 (depth in `not`/`if`, `%a!type%`) is the coder's before stage 3. 83's finding 2 is for stage 4.
- Run the bench at the branch's end (59).

## Code example
```
anyOf: [{x: {a}}]   if k = "1" then {x: {b}}
{k: "1", x: {a, b}}  ->  {k: "1", x: {b}}      a is gone (the bug)
```

## v11 (f7a8a44d9: 96, 97, 99, stage 3) — FAIL
Writes drop what only a part names (1, 2); row order changes `is` (3); `list<number>` write 2.9x (4); C# set keeps a fieldless schema (5). See v11/report.md. Next: coder, then re-review.

## v12 (stage 4, 1885bad67) — FAIL
`exists` true on a failed read (1); key from data in the schema error (2); three messages name no field (3). Cost identical. See v12/report.md. Next: coder.

## v13 (76462bcf4, a0bd8154a) — FAIL
Two quiet losses (file with no own fields; `if`/`not` inside a part field), write cost 2-5x where a part says the field, older: member write on a text does nothing. v12 fixed. Next: coder; then v14 for 104/111/108.

## v14 (3b4688f2d, 7aa82e9e4, 3f8b77c0f) — FAIL
111 ways that fail (list, text), file named without folder; 108 body not its type stops the recovery, problem+json bytes, shape; 104 ok. Gate as expected. Two write-loop mutations survive. Next: coder (with 112).

## v15 — review of 112, 113, 114 (173aedec4): FAIL
Report in `v15/report.md`. For the coder: (1) `whole.IsOnlyChoice` against the `asked` rule, (2) `+plang` at
http `code/Default.cs:471,639`, (3) `make/this.cs:167` false refusal, `IsAsked` has no test. Shape of `make` answered.
Next for me: the architect's `data<T>.Fail` throws trial (mutation only, nothing kept).

Trial (`data<T>.Fail` throws): `v15/trial-read-throws.md`. Reverted, nothing kept. Next: v16 on the coder fixes for 118.

## v16 — fixes of 118 with 115, 119, 120 (b0f7bc916): FAIL
Report `v16/report.md`. For the coder: a limit for `Sided` (15 files stack-overflow), `anyOf` name under an applying `then`,
one rest of the false refusal. My three v15 findings: 2 and 3 fixed (but for that rest), 1 fixed for a condition only.

## v17 — 0869c5200, a row-shaped dict in a snapshot (123.1): PASS
Report `v17/report.md`. Outside it: S431 (4 rows) red since 115 (`exists` says yes for a null `%!error.detail%`), for the v16-fixes review.

## v18 — e80ec117d, plain json holds no rows: PASS
Report `v18/report.md`. Next: the coder's v16 four plus the `application/plang-goal` door (133, row 33): check every format whose type
reads itself (IDecode), a code.load dll included.

## v19 (c2efe27f0, f757c8f17, aa0319bf2, 49c209039): FAIL
- A write can drop a nested field silently where the parent refused it (c2efe27f0, make.Set).
- A body nested 63 deep saves to a .plang file that reads back DataHashMismatch (49c209039).
- Next: coder fixes both; v20 is stage 5 first commit (f91328532). Probe sources are in the session scratchpad only.

## v20 (f91328532, stage 5 first commit): PASS
- No own finding. Per-row Is on equal short forms: 20 fields 21 us, 100 fields 167 us. A 100-part file read again: 130 KB per Is.
- Next: rerun the 19 seeds on the coder's fix for v19 finding 1, and the depth sweep for finding 2.

## v21 (cbef1e44b): PASS
- Both v19 findings fixed. Nothing gets past Raw with skipInputValidation.
- Next: stage 5 second and third commits when the coder sends them.

## v22 (f8deac430 and 9d850d080, stage 5's second commit): FAIL
- Kept value under then/anyOf: list.add appends twice, reverse does nothing, remove takes two (Variable.Change redoes when dict.Shaped remakes).
- Kept value takes nested writes its file refuses (then/else/anyOf); S526's inside-write row passes only by its first write.
- Older: `%form.a% = {…}` isn't checked against then/else/anyOf, fresh.
- Probes that keep and read back across sub apps need `AsOneTest()` (extend SchemaStoredTests).
- Next: review the fix, then stage 5's third commit. Report: v22/report.md.

## After v22 (architect, ruling 150)
- Findings 1 and 2 taken. Fix shape: an object taken out of a kept value knows what it came from and opens to what that says of it; the `dict.Shaped` branch and ruling 146 go; `Change` asks `Rebind`'s `Lost`.
- Finding 3 is as ruled, not a finding again (103(1), 106, rows 8h/8q/8t): the file alone takes a whole object, `validate` stops on it.
- Review the fix, look first at: (a) are a form's parts settled once for 10,000 rows; (b) does a row taken out still hold the whole list after it's opened.
- Then: `IsAddress` askers, `Put` and `By` in the new shape. 144's cause (restore types every object) is in 150.

## v23 (d15727945, 0ab13c34e, the fix for v22): FAIL, one finding
- v22's blockers fixed. New: a row taken from a kept list holds the whole list until it is asked for something (`schema/holder`).
- No holder found that makes a value anew (151, `Change`). Cost per row is high but older than this fix.
- Probe note: the memory-mode store hands back the same parsed value for a key read again; measure with a key per read.
- Next: review the fix with stage 5's third commit (152). Report: v23/report.md.

## v24 (a7ae1ac79, 73ecf913a, a kept list names its rows' schema once): FAIL
- A snapshot loses lists of text under a schema: `make.Entry` parses a string's content as json; a record-like text reads as another value.
- A row holds the whole value through a closure in `make.Kept`; `list of order` (a schema file) has a holder, S537 red.
- Probe note: `store` writes these rows with records, `snapshot` writes them bare; run both.
- Next: review the fix; `Tools/Bench` for stage 5 when load is under 3 (not run yet). Report: v24/report.md.

## v25 (4bc4823d7 the restore's walk, d7a2e2640 whole numbers): FAIL
- The whole-numbers commit breaks lists of duration (iso, short) and size (iec, si), at the type list's `Entry`; a one-line
  fix is confirmed by mutation.
- The restore's walk: the same goals load as before, restore bytes per row about halved. Nothing found.
- Older, seen: a single size from a number comes back empty from the store.
- Next: review the fix; the kinds of schema (156); the bench when load is under 3. Report: v25/report.md.

## v26 (70999e672, a type per kind of schema): PASS
- Probes on it and on its parent give the same output; a row holds the same. Two small placements noted.
- Next: the list rows fix (163), same round; then the bench when load is under 3. Report: v26/report.md.

## v27 (c0fcec0bd, a typed list's rows are born as its rows' type): FAIL
- A `list<choice<V>>` row throws now: `%!app.goal.list.setting.visibility%` can't be read once set. Cause: the list's
  element type is the glued name `choice<visibility>`, not `{choice, visibility}`.
- Also: `Lower` (49ae60442) leaves a raw string row a string. Everything else holds, old saves included.
- Next: review the fix; the bench when load is under 3. Report: v27/report.md.

## v28 (stage 5's last round, e1eff7661): PASS, to security
- Same behaviour as 70999e672 but for the mended list; no new red test. Births and requests allocate 12-23% less than at
  the branch's start, no slower. Report: v28/report.md.
- **Next:** stage 6 (53e95b1fa, 13f5b0775, 2327a58c6, 710ecbb6e); then decision 174 (the architect, Ingi's yes): read and
  measure work done at birth that nobody asked for, in the core types, variable, call, context, goal/step/action; a table
  biggest first (place, what is made, who asks, bytes, births per request and per root start, commit). No fix.

## v29 (stage 6, at 710ecbb6e): NEEDS WORK, small
- The C# does what 168-177 say. Open: `query.notes.md` still says never to write `"retry": 0` (the builder's);
  `file.Literal` a naked list, `Named()`/`Shape()`, `ToString()` in OpenAi (the coder's). Report: v29/report.md.
- **Next: decision 174** (above).

## Notes taken before v28: 277537b69, 5390a365d (165), payments (164), a sub app
- 277537b69 probed early: v27's finding 1 is mended. The empty default's `choice<visibility>` name fails nothing through
  `list.add`, a row set, or the store and a snapshot; same output as before c0fcec0bd.
- Seen there, older: `list.add` puts a `text` row in a choice list, so `"nope"` is taken and read back as itself; a kept
  list of choices reads back typed `list<choice>` (the set gone from the name, the rows still right).

## v30: decision 174, done (`v30/birth-cost.md`)
- Births nobody asked for: about 48 KB of a 209 KB request. Biggest: the `Owns` closure over all 142 types (23 KB),
  a context's two unused dictionaries and trace (8 KB), empty `event.on` (4.6 KB). `context.GetOrCreate` has no caller.
- Root start: catalog actions 94 KB, format kinds 93 KB, kinds made by reading `Alias` 54 KB.
- Sent to the architect, who brings it to Ingi. No fix to the coder.

## Waiting: the round of three commits (stage 7 50bfde3ac, 180 fix 2eb8bb5dc, small shapes with 77), coder says when
- Architect: measure a schema file with many parts and an `if` (20, 100, 300 parts, one value; 1,000 rows differing in
  which parts apply), bytes and time beside 3ca3adad0 where it ends; `whole.Asking` gathers again per field and looks in a list.
- An ordinary file with one `if` must not cost more than before.
- Try to find anything that still writes in a type a file's values share (row 46).
- Also: does `raw.ToString()` behave otherwise once stage 7 is in (181).

## v31: stage 7, 180, 77 — PASS (`v31/report.md`)
- Next: the small commit for 191 (a set found by schemas with name and kind; what an asker asks gathered once). Run the count
  again with scratchpad `ZzPerTests.cs` (counters in a throwaway worktree): 249 of 249, ordinary file no dearer.
- Open small: `whole/this.cs:71-78` naming, `make.IsDeeper` second read.

## v32: stage 8 — FAIL (`v32/report.md`)
- Owed: the goal walk again (scratchpad `ZzWalkTests.cs`, base bc405b30a) once 212 is in, with 211; `S829` green then.
- Scratchpad `ZzHopTests.cs` compares build and run per hop (`ZZ_MORE=1` for the anyOf shapes).
- After 212: walk clean, PASS. Owed: one look at the coder's tidy commit (213, 214).
- Last look at stage 8 (216, 225) at 5965d72be: FAIL on tests only (`v32/report.md`, last section). Owed: a row for
  security's parted write (`v32/TooDeepPartedWrite.cs`), and rows for the surviving field-check mutations.
- Last round at ebf1d49b6: stage 8's C# PASS (`v32/report.md`, last section). Nothing owed.
