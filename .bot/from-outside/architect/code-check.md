# from-outside: what in the plan no longer matches the code

Read by the coder on json-append 12b1d52a0, 2026-12-28. Nothing was run, and the architect hasn't checked it yet. The plan isn't changed: its scope is being talked about with Ingi. Settle these before it goes to a bot.

1. **`View.Out` isn't only what came from outside.** The program's own values are read in it too: a name made while the program runs (`type/this.cs:510`), every plain source (`source.cs:316`), a member set from a value (`type/property/this.cs:154`), json being opened (`kind/json/this.cs:89`). So the rule can't stand in `View.Reader`. What tells the two apart today is the `wire` (`item/wire/this.cs`): a slice cut out of plang's bytes, holding the view it was written for. A direction, not a worked out shape.
2. **`View.Reader` isn't the only door.** `View.Make` (`View.cs:389`) goes to `Registered` directly, and with no reader to the type's own birth. Records read their members through it (`kind/reflection/this.cs:254`).
3. **`type` isn't in the table of what may come in,** and every row reads its type through a reader (`data/reader/this.cs:70`).
4. **`table` isn't in it either:** csv is read as one (`table/this.cs:26`), and test 15a has csv. `.html` and `.css` files are of type `code`, which is left out on purpose, so "sends its content: a text" doesn't work for them.
5. `InAttribute` is at `View.cs:973`, still unused and for properties only.

**Needs a run:** the points the plan marks "run" (`DataHashMismatch`, the `.plang` address, json lines, the lone surrogate), and test 2: bytes nobody opened are pasted into what is sent (`View.Out.Pastes`), and whether a reader is asked there is open.

**Still true:** the rest of what the coder looked at, among it `read https://friend.com/x.pr` being read as the build's own.
