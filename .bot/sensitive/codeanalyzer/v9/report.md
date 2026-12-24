# sensitive 66 to 76, at 7b961b59a: the fixes hold; NEEDS WORK on three smaller things

## Run by me
- Sweep: 1 red of 2811 in Modules; the other suites green. No recorded llm answer or `.pr` changed since 4de304de1.
- 60 sends for each of 16 sender shapes, `!Url`, `!RequestHeaders`.
- The relay (5,000 and 20,000 records), the join, 10,000 rows, the digests, the json cases, the store's rows, a goal
  as stored. Against 4de304de1 and, for the relay, runtime2.
- Seven literals whose written and settled rows might not match.
- `Tools/Bench/run.sh` (birth, request, ptest), row added.

## What holds
- **66:** 0 of 60 for every sender: request body, form, `Header=%x%`, `DefaultHeaders=%x%`, a header entry, url,
  upload, `file.save`, to a url, binary, program input, `terminal.send`, `Environment=%x%`, an entry,
  `Parameter=%x%`, an entry. `!Url` and `!RequestHeaders` keep `****`.
- **72:** whole, nested, inside a literal, unpacked archive, json and jsonl: all plain. The store's and a goal's
  stored bytes are the same as at 4de304de1.
- **67:** relay as plang 61 MB for 20,000 records (595 at 4de304de1; 43 before the branch's look).
- **73:** 10,000 rows in `Send` 36 MB, as `Out` (117 and 57 before).
- **71:** 10,000 digests and 2,000 judged sends add no rows to the table.
- **Bench:** birth 53 KB / 2204 KB, request 243 KB / 4036 KB, held 2.2 MB, `plang --test` 338/0: in band.

## Findings

**1. Medium (75, 78; pattern 12): a message list that is already typed sends its held content as null.**
`llm/query.cs:75` returns a `list<message>` as it is, so `From` never runs; the message's `Content` is null and what
it held is in `_content`. Run at ff6413d6b: the llm gets `[user: <null>]`. 78 makes the write refuse; the query does
not write. Two answers to "what is the content". No formal step I tried makes such a list (`list<message>` is not a
name there): I made it in C# as `LlmTypeTests` does. Fix: every element goes through `From`.

**2. Withdrawn in its time claim** (rerun at load 7-11 with `relay-probe.cs.txt`, after the coder could not reproduce
it). Time follows size: 5,000 / 10,000 / 20,000 records take about 460-690 / 970-1650 / 2040-3040 ms, the same in
`View.Out` and `View.Send`. The 7 s was one run under load. The allocation stands (105 / 211 / 425 MB, linear, 68's
price), and the guess about the weak table is wrong: only `Open` fills it. As first written:

**2. Medium: relaying a received dict to json costs 424 MB and 7 s for 5.4 MB** (20,000 records).
```
5,000:   plang 15 MB, 68 ms    json 105 MB, 468 ms    write a literal as json 40 MB, 113 ms
20,000:  plang 61 MB, 312 ms   json 424 MB, 7,244 ms  write a literal as json 164 MB, 581 ms
```
Reading is 72's price; the time is not linear (4x the records, 15x the time), where the others are. Load was 17, but
two runs gave 5.9 and 7.2 s. My guess, not measured: every slice read keeps its parse in a weak table per context.

**3. Low: `terminal.start(Parameter=%password%)` is now refused** (ran at 4de304de1: sent; now `SecretInside: the
value is a secret, and this step would use it as ****`). The step names it, so 20 would send it. If the refusal is
meant, the words are wrong: nothing here would use it as `****`, and the variable isn't named.

## Try to break
- **1 `IsPlain`:** no way found. By reading, not run: it allows a closed set of type names, checks every `type`
  object whatever the key's case or escaping (wider than either reader's match), and gives up on `property`, a
  nested kind, anything deeper in a type and json it can't read. A dll's own type under the name `text` is taken
  for plain, but only plang's own `sensitive` is masked, so it changes nothing.
- **2 the five fields:** what goes out is decided by `_secret`, `_inside` and the keys of `_name`. The names in
  `_name` and `_whole` are words only. `_looked` is cost only (a signed send's second write). Nothing to remove
  without losing one of those.
- **3 the walk:** seven literals (colliding variable keys, lists, a variable row beside a literal row): every one
  stopped, nothing sent.
- **4 owners:** `[IsNotNull]` in the property's emission is right. The message's birth is right; `From` copies the
  members by hand, so a new one is dropped. `list/query.cs` `Open` rebuilds the query's dicts and lists in the
  action (values too, and `dict.Set` once per entry): it is the query type's birth. By reading.
