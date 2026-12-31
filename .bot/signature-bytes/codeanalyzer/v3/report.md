# signature-bytes stage 2 (what plang keeps): codeanalyzer v3

Reviewed `d2f655e86e..58eb6dc538` (production: `b299a1a8c7`, `e05f201360`, `d101e8b050`, `210de92051`, `abc6948b3f`,
`877e0bc363`).

**Verdict: FAIL.** One finding sends `!` notes out of the app. The rest holds.

## Findings

### 1. A normal file's own signature, sent as a value, carries every `!` note (pattern: a choice belongs on the element)

Confirmed by probe. `%order!note%` and `%order.lines[0]!note%` were set, the value saved to `order.plang`, and read in a
new run of the same app:

| Sent on a plang channel | The notes are in the message |
|---|---|
| `%back%` | no |
| `%back!signature%`, `%back!signature.list%` | no |
| `%back!sender%` | **yes, both** |
| `{"s": %back!sender%}` | **yes, both** |

(`save %back!sender% to 'who.json'` holds none.)

The plan's rule: "A signature over a record the app keeps is never sent on (6), a normal file's too", and for a friend
who was given the file, "the message holds no `!`". `signature.View` is taken from the arrival's view
(`type/item/signature/this.cs`, the reading constructor). A file is read in `Out`, so the file's signature says it is a
sent one, `Crosses` answers true, and `Write` pastes `Record`, which is the app's record with `properties` and `inside`.
A row is read in `Store`, so it doesn't cross. `TheSignatureOverWhatTheAppKeeps_IsNeverSent` has the store row and the
closed file, not the normal file, and asks only about `%x%`, not `%x!sender%`.

It takes a program that sends the signature itself, so it is narrow. But the notes are what the app keeps to itself.

Fix, proposed and **not tested**: a signature whose record holds a signed layer is the app's own keeping, whatever view
it was read in, so `Crosses` answers false for it, as for a row's. It then goes out as its claims, with no bytes, which
is what a row's signature does today. The test to add: the normal file row of the test above, sending `%x!sender%`.

### 2. Two refusals of stage 2 have no test (pattern: one door)

Mutations, one build, both reverted. 677 `encrypting` tests and 211 `signing` tests: only the 3 known reds.

- `data/reader/this.cs:137`, "beside a signed layer a record says only the name, …": with `||` made `&&`, nothing is red.
  No test puts `type`, `property` or `variable` beside a layer. What would be let in is ignored, not read, so the harm
  is small.
- `data/schema/signature.cs:62`, `isUnder`: with `true`, nothing is red. `ASignedLayerDeeperDown_IsRefused` nests
  through a record's `value`, which is refused for another reason (no arrival there). The form the line is for is two
  signatures directly over each other and then a record holding a layer.

Both are plang-coder's or the test designer's: one test each.

### 3. Names (patterns: one concept, one name all the way down; creative name)

- `signature.list.About(data)` writes onto the data. It is `inside.Put` one level up, so call it `Put`. As it is,
  `About` is three acts: `list.About` puts notes on, `Writer.About` writes them out, `Hop.About` writes a slot back into
  its parent.
- `Apart` (`signature/list/this.cs:42`) names a quality, not what it holds: the signatures each checked from their own
  chain. `Heads` would say it.
- `Hop.Nowhere` answers an error: `Unkept` says what. `Hop.Changed(parent, written, …)` is one letter from
  `data.Changed()`, which drops a signature; this one decides whether to, and hands `written` back.
- `Stays`, `IsInRecord`, `Holds`, `Depth`, `inside`: fine.

### 4. A nonce is compared by its text (value answers equality)

`identity.cs:104`: `top.Nonce.ToString() == sender.Nonce.ToString()` → `top.Nonce.Equals(sender.Nonce)`.

### 5. Readability, small (pattern: one question, one answer)

- How deep the writer goes is computed twice: `signature.list.Depth`, and `Deepest + (top.Chain.Length + 1)` in
  `identity.Signed`'s local `Over`.
- `identity.Signed` now writes three shapes (message, row, file) and changes `view` in the middle (`view = file.Sent`).
  A second local (`sent`) would leave `view` as what the caller asked.
- A file save of a signed value walks its rows twice: `new inside(...).IsEmpty` to decide, and again to write.

## Checked and holding

| Guard switched off (all reverted) | Red |
|---|---|
| `IsOwn` on a file's `!` | 1 (`APlangFile_ReadByAnotherApp_GivesNoNotes`) |
| `!arrival.Sent` on a file's `!` | 2 (`TheAppsOwnFile_Arriving_GivesNoNotes`) |
| a row's signature dropped before a send | 4 |

- A write through `!data`, `!property`, `!parent`, `!signature` or `!first` on a signed dict changes nothing and keeps
  the signature true (probed: nothing stale was sent). The messages say `%Data!data%` where the step said `%order!data%`.
- Gone as the plan says: `Data.Digest`, `View.Arrived`, `View.Signed` with `whole` and `opened`, `signature.Over`,
  `Arrival.Over`, `Reuse`, `SignedFormNotKept` (the docs still name it: docs bot).
- Locked core: the record with `inside`, `View.File`, `View.Saved`. I saw no public addition beyond Ingi's yes. The
  `[Out]` on the llm module's `message` and `tool.call` is that module's own.
- The repeated `View` question is in the backlog; not raised.
- Known and waiting: `variable.list.Replace` (3 reds in what I ran).

## Cost

Bench, this box, at load 26, so bytes only. Against stage 1's row (`c7f88c1869`): sub request 172 → 172 KB, root request
3,342 → 3,352 KB (in the band), held 1.6 → 2.1 → 2.1 → 2.1 MB, flat.

A store row, probed at `d2f655e86e` and `06a71743df` (bytes per save, per read, held per value read):

| Row | Save, stage 1 → 2 | Read | Held | Row size |
|---|---|---|---|---|
| unsigned, 1 line | 23.9 → 24.0 KB | 14.3 → 13.2 KB | 1.5 → 1.6 KB | 498 → 498 B |
| unsigned, 200 lines | 85 → 92 KB | 63 → 48 KB | **15.4 → 22.5 KB** | 7.4 KB |
| signed, 1 line | 59 → 36 KB | 55 → 27 KB | **3.0 → 3.8 KB** | 1,096 → 1,067 B |
| signed, 200 lines | 1,823 → 781 KB | 2,744 → 236 KB | **77 → 123 KB** | 38.1 → 30.9 KB |

Reading costs much less. What has grown is what a value read holds: its signature keeps the record's bytes (7 KB for the
200-line row, which is the growth), as the plan says it will. For an unsigned row that copy is only asked for again by
`Stays`, which doesn't need the bytes; nothing to do now.

## Run

About 25 minutes, load 14 to 60. Longer than five because each mutation is a build and two test filters at that load.
