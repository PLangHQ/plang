# data: a reference, settled where it is written

A Data whose value is a reference (`%x%`, `%!goal%`, `%Now%`: `IsVariable`) names another Data. `Settle()` answers
that Data as it is here and now: a pointer to the same value (the item is shared, never read), a computed
(`DynamicData`) computes now, and the result keeps the reference's own name and result flags.

## Entry points

```
data.Settle()                                         data/this.cs:150
├─ holds no variable, failed, or signed → itself
├─ holds variables without being one → Rendered()      :167  — its value door, asked of a copy, since the Data may be a
│                               program's, shared by runs; a name it can't read fails the render
├─ Follow(Context)                                     :126  — the name-hop, with the reference's own context; no value door
│  └─ the miss (nothing named) → no value (NotFound), failed with VariableNotFound, as reading it anywhere. The only
│                               settled answer with no value: told apart from a variable holding a failure.
└─ named.Copy(Name, named's context)                   :719  — DynamicData's Copy computes now (:978)
   + this one's Handled / Returned / ReturnDepth
data<T>.Settle()                                       :816  — the settled Data made into the slot's type; content not yet
                                                               read stays unread, a miss stays no value
```

The callers that decide what a step answers and what a name binds:
- `goal/step/action/this.cs` `Attempt` — every attempt's result (a retry's too) leaves settled, after what is
  bound after its start (the cache keeps the attempt's own) and before the error outcome, so `on error` sees a
  miss: `return %!goal%` is the callee, `%Now%` the moment of the return, a returned call argument the callee's.
  `%!data%` is that result.
- `type/item/variable/list/this.cs` `Set` — `set %y% = %x%` binds what `%x%` names, renamed to `y`; a miss leaves
  `y` unset (a NotFound), keeping nothing of the reference, so a later `set %x%` doesn't reach `y`; an `%x%`
  holding a failure binds that failure.

## Tests

- `PLang.Tests/Runtime/App/Goals/ReturnTests.cs` — the goal, the step, `%Now%`, a call argument, the caller's
  `%!data%`, a returned reference to content not yet read (stays unread, same instance), and `return %missing%`
  (fails VariableNotFound, the next step doesn't run, the step's `on error` catches it).

## Known faults

- **The result's control flags ride on the value's Data.** Returned, ReturnDepth and Handled are carried by hand
  at every place a Data is copied or retyped (`Copy`, `Clone`, `From`, `Settle`, …). They are facts about the
  action's result, not about the value.

# data: truthiness and emptiness — two questions, each the value's own answer

Whether a value is truthy is the value's own answer (`item.IsTruthy`, `item.AsBooleanAsync` for I/O: a path's "does
it exist"), and so is whether it is empty (`item.IsEmpty`: nothing in it). They differ: `0` and `false` are not truthy
and not empty. A value that doesn't exist is not truthy, and is empty: an absent Data (`IsInitialized == false`: an
operand left out, a field a schema has that wasn't sent) holds the null item, which answers for it — no `IsInitialized`
check anywhere on the way. So null, `""`, `[]`, `{}` and an absent value are empty; `"  "` is not (whitespace is content).
A file is asked once opened: one of 0 bytes reads as nothing or as an empty value of its type. A variable that
names nothing (never set, or a property its value hasn't) is no absent value: its read fails with VariableNotFound, and
that failure is the answer.

## Entry points

```
data.ToBooleanAsync()                                 data/this.cs:690 — THE door
└─ Held()                                              :712 — what this holds, read as a question asks it
   ├─ failed already → Peek() (not read again; the failure stays the answer's)
   ├─ Follow(Context)                                  :126 — a reference: the Data it names. One that names nothing is
   │                                                         failed with VariableNotFound; a field a schema has that
   │                                                         wasn't sent is the null item, with no error
   ├─ named.Value()                                         — a literal parses ([] → list), a template renders,
   │                                                         a file's content is read
   └─ a failure on the way (nothing named, a parse, a read, a variable holding one) → this Data's, answer the absent item
   then item.AsBooleanAsync(context)                  type/item/this.cs:771 — default IsTruthy (:682)
data.IsEmpty()                                        data/this.cs:698 — Held() as above, then item.IsEmpty(context);
                                                             a failure on the way answers false
data.ToBoolean()                                      :682 — sync: Peek().IsTruthy(), no read
data.HasValue                                         :549 — presence ("was it given"), a different question:
                                                             "", 0 and false are present
```

The questions asked through it (`data/Operator.cs`). In each, a failed operand is the answer, whether it failed before or
on the way, so a variable that names nothing answers VariableNotFound whichever operator asks:
- `Operator.Truth(data, context)` :185 — a value's truth as a plang bool, the door's. Asked by: a condition with no
  Operator (`condition/code/Default.cs:18,21`), each side of `and`/`or` (`Logical` :139; the right only when the left
  doesn't decide).
- `Empty` :193 — whether the value is empty, `data.IsEmpty`'s. Asked by `isempty` (:48) and `isnotempty` (:49, negated).
- `Equal` :201, `Contains` :236 (`in` too) and `Worded` :249 (`startswith`, `endswith`) read each side through `Held()`:
  a field a schema has that wasn't sent is null, so `%form.phone% == null` is true, and it contains and starts with
  nothing.
- `IsType` :153 reads the right through `Held()`; the left is followed, and the Data it names says what it is.
- `Ordered` :65 reads through `Compare`, the value door. A NotFound Left handed in by `list.query`'s where (an item's own
  missing field) is no match.

Presence callers (`HasValue`, never truthiness): the generator's typed slots (`Emission/Property/Data/this.cs:176,178`
— a written `false` beats the setting and `[Default]`), http `Body` (`http/code/Default.cs:67`), crypto hash/verify
(`crypto/code/Default.cs:16,55`).

## Tests

- `PLang.Tests/Modules/App/Modules/condition/IfHandlerTests.cs` — through the real read path: a variable set to null is
  empty; `""`, `[]`, `{}` are empty; the `[]` / `{}` literals; a set value (and `"  "`) is not; `isempty`,
  `isnotempty`, `== null`, `!= null` and `>` on a missing property are VariableNotFound, and so is ordering a variable
  never set; `write out` of a missing property surfaces VariableNotFound; a failed read (`%broken.a%` over bad json) is
  MaterializeFailed, not empty.
- `PLang.Tests/Generator/Generator/GivenSlotTests.cs` — `list.split(Empty=false)` stays false.
- `PLang.Tests/Data/App/DataTests/DataTests.cs` — `Truthy_*`, `HasValue_*`.
- `test/module/condition/if/MissingIsEmpty.test.goal` — the same in plang: a missing property stops the step.
