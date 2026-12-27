# from-outside, read as an attacker (by reading at 7ae0c3e45, nothing run)

The plan asks the question "has this type the mark?" where a row's type is read (`data/reader/this.cs`). There the row's
**name** is known, and the name isn't always what gets made.

1. **A list's kind names what its elements are.** `{"type": {"name": "list", "kind": "goal"}, "value": [ {…a goal…} ]}`:
   `list` has the mark. `type/item/list/serializer/Reader.cs:32-47` takes the reader of the element type from the kind and
   hands it each bare element. So `list` of `goal`, of `variable` (bare `"%s%"`), of `path`. A dict's kind: check the
   same, I didn't find its reader doing it.
2. **`binary` with a kind it doesn't hold is read as the type that kind names.**
   `type/reader/this.cs:89-97` (`Narrowed`): `{"name": "binary", "kind": "pr"}` finds `.pr` is `goal`'s and takes goal's
   reader. `binary` has the mark.

So the rule should ask the type that is **made**, at the one place a reader is chosen (`View.cs:375-383` and the element
reader), not the name written on the row. Test 6 should also send each refused type as a list's kind, as a binary's kind,
and in a value's `property` / `properties`.

3. **Kept unread** (the plan's "to look into" 4): the door is the view, and bytes kept unread are read back in `Store`,
   which skips the rule. What is kept has to remember it came from outside, or be judged before it is kept.

Looked at and found closed: a `template` mark from another app holds no variables (`type/item/source.cs:81-84`: only
the build's own or content with an origin; a message's read sets `Location`, not a source).
