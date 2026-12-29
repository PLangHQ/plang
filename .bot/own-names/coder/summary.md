# own-names — coder

**Version:** v1. Plan: `.bot/own-names/architect/plan/start.md` (decisions 1–6).

**What this is.** A value's `properties` come with it from whoever sent it, and `%order!path%` read them before plang's own
answer. Now plang answers first, a name plang answers can't be set, and a property a step sets is kept and is a change.

**What was done**
- `PLang/app/type/item/variable/code/Property.cs`: `Fact(previous)` is what plang says (Data's members, the value's facts,
  the facts of what it came from), the first that holds something. The read asks it, then the properties. The write asks it
  too, and is refused (`VariableNotWritable`) when it answers.
- `PLang/app/type/item/source.cs` `Fact`: raw characters are opened only for a fact their type has (a reference's, a dict's
  `key`: an empty value of the type is asked). An `item`, whose type doesn't tell, is opened only when no property has the
  name, so `%answer!cost%` leaves the answer unopened.
- `PLang/app/type/item/content/this.cs`: `!kind` is a reference's fact, so it is the same after a use; `!size` is waited
  for, and its answer or error is the answer; each variable gets its own copy of the properties a read brought.
- `PLang/app/type/item/variable/code/Variable.cs` `Binding`: content nobody has read is opened before a write.
- `PLang/app/type/item/variable/code/this.cs` `Rebind`: a property is written on what the variable carries, not on a copy
  that is put back whole, so properties set at once all land.
- `PLang/app/type/item/variable/list/this.cs` `Replace`: a member write keeps what the binding carries, so a note set beside
  it isn't lost; what a task read from its caller is copied instead.
- `Variable.Binding` always starts from what the name holds where a write lands, so a note a task sets on its caller's
  variable is the task's.
- `PLang/app/type/item/history/this.cs`: an add puts a new list in place, since the value a file parses to is shared by its
  holders and every `!` write now reads the history.
- `PLang/app/data/Properties.cs`: safe for writes at once.
- `Documentation/v0.2/variables.md`, `doc/variables.md`.

**Tests:** `variable/PlangAnswersFirstTests`, `HistoryTests`, a `!type` byte pin in `SchemaStaysTests`, `test/plan/own-names` (4).

**After the review:** `IsAnswer` no longer makes a type on every read; the note beside a member write; a test for the check in
`Variable.Open`. Left for the backlog: a use beside a first write on a file with properties of its own.

**Example**

```plang
- read file 'inbox/order.plang', write to %order%
- write out %order!path%          / where the file is, whatever its sender wrote
- set %order!note% = "checked"    / kept, and %order!signature% is empty now
```
