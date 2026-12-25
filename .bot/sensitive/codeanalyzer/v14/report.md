# sensitive 91, 93, 94 (53787829a): PASS

## Your questions
- **Mutations** (17 new tests): `Settle` only, no judging: 7 red. `Judge` without `Look`: 7 red. The old `Look`: 6 red.
- **`Lowered`'s switch is not needed.** The loop already has the slot: `slot?.Peek().Type.Name`, handed to `Lowered`,
  passes all 17. The switch over what `Stored` holds is a second way to get the same Data. Small, not blocking.
- **`Look`'s change moves no send's error.** 24 sends of a secret inside something (an unread slice, a list, a deep
  dict; save as json and plang, post, a program's input) answer word for word as at 29e975005.
- **No bench.** The look is one walk of a value per write to a `!` name, and nothing on birth or a request writes one.

## Behaviour, before and after
- `%form%` onto a header setting or an entry of one: taken before, stops now. A secret the step names (by itself, in a
  literal, in a text, `Type="dict"`) is taken. `%!app%`, `%!app.actor%`, `%!app.module%`, `%Now%`, `%MyIdentity%` onto
  an entry: ok as before. `%!app.goal.current%` now stops (the goal holds the step that names the secret).

## Seen, not blocking
1. **One change nobody asked for** (`variable/code/this.cs:53-57`): a failed `Data` written through a path of the
   program's own (`x.err`, `!data.err`) was stored; now the write answers the failure and stores nothing. `IsApp` moved
   the early return out from under `given.HasVariable`. Run from C# only. An ignored error from `file.read`, `list.add`
   and `goal.call`, written in the same step and the next, is the same before and after: I found no step that gets there.
2. **94 says no setting that is sent is a list.** Two are: a program's `parameter` and `signing.sign`'s `contracts`.
   `list.add` puts a form with a secret into both unjudged, and both stop at the use (`SecretInside`,
   `SecretInContract`), run. Nothing gets out; only the sentence is wrong.

## Run
- Sweep: 1 red of 3055 in Modules (the teaching file), my 60-send probe in it; the other suites green.
- 60 sends for each of the 16 shapes: 0 had the secret out.
