# Assert Module

`assert` demands that something holds in a PLang test. When it doesn't hold, the step fails and shows both sides, which stops the current goal.

## Actions

### compare

The module has one action, `assert.compare`. It asks what an `if` with the same words asks, with the same operators.

```plang
- assert %total% equals 40
- assert %retries% is at most 3, "gave up in time"
- assert %tags% contains "urgent"
- assert %title% is not empty
- assert %price% is a number
- assert %paid%
```

**Parameters:**

| Name | Type | Required | Description |
|------|------|----------|-------------|
| Left | item | yes | The value tested |
| Operator | operator | no | The comparison. Left out, what must hold is Left's own truth, as in `if %paid%` |
| Right | item | no | What Left is compared to. Left out for `is empty` / `is not empty` |
| Message | text | no | Custom error message |

| The step says | Operator |
|---|---|
| `equals`, `is 5`, `is true` / `does not equal`, `is not 5` | `==` / `!=` |
| `is less than`, `is more than`, `is at least`, `is at most` | `<`, `>`, `>=`, `<=` |
| `contains` / `does not contain` | `contains` / `notcontains` |
| `starts with`, `ends with` and their negations | `startswith`, `endswith`, `notstartswith`, `notendswith` |
| `is in [..]` / `is not in [..]` | `in` / `notin` |
| `is empty`, `is null` / `is not empty`, `is not null` | `isempty` / `isnotempty` |
| `is a number` / `is not a dict` | `is` / `isnot`, with the type's name |

`assert %x%` asks whether `%x%` is true by its own truth (`0`, `false`, `""`, an empty list and a path that names nothing are not), while `assert %x% is true` compares it with `true`.

## Empty

`is empty` holds for a variable or field with nothing in it, an empty text, list or dict, a table with no rows, a folder with nothing in it and a file of 0 bytes. `0` and `false` are not empty. `is null` is the same question as `is empty`.

A variable that was never set is not a pass: the step stops with `VariableNotFound`. To assert that a variable is or isn't set, or that the thing is there, use the [two questions](../../doc/variables.md#a-variable-that-was-never-set) an `if` uses:

```plang
- assert %result% is set
- assert %cache% is not set
- assert %report% exists
- assert file 'summary.pdf' exists
```

## Error Behavior

A failed assertion returns an `AssertionError` with what was expected and what was there, for example `Expected: >= 0, Actual: -1`. A custom message comes before it. A secret shows as `****`.

`assert` with only values written in the step (`assert 1 equals 1`) answers the same in every run, so the build refuses it (`AssertUnvarying`).

### A value that can't be read

`assert` and `if` never judge a value they couldn't read. If reading one side fails, that error is the step's answer: there is no verdict, and `if` runs neither branch.

A variable that was never set, or a field the value does not have, stops the step with `VariableNotFound` before anything is judged: `assert %user.phone% is empty` stops when `%user%` has no `phone`. A field that is there with nothing in it passes `is empty`; it contains nothing, starts with nothing and is in no text.

## Example

```plang
Start
- set %items% = ["apple", "banana", "cherry"]
- count items in %items%, write to %total%
- assert %total% equals 3, "should have 3 items"
- assert %items% contains 'banana', "should contain banana"

/ Test after modification
- remove 'banana' from %items%
- count items in %items%, write to %total%
- assert %total% equals 2, "should have 2 items after removal"
```
