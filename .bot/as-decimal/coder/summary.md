# as-decimal — coder

**Version:** v1. Plan: `.bot/as-decimal/architect/plan/start.md` (decisions 1–10).

**What this is.** `set %price% = 3.10 as decimal` made a double, and a decimal beside a double stopped the calculation.
Now `as` gives the kind it names or an error saying why it can't, and a decimal wins over a double.

**What was done**
- `PLang/app/type/this.cs` `Make`: a value is held only when it is of the kind asked for; of another kind, its class's own
  `Create` makes it, and a decline is the answer.
- `PLang/app/type/item/number/this.cs`: asked for a decimal, `Clr` takes the characters the number was read from (its
  history has them), else the value. `ToDecimal` refuses a double no decimal holds; a number its kind can't hold is
  `NumberOutOfRange`, in plang's words.
- `PLang/app/type/item/list/this.Generic.cs` `Element`: a row that is a number of another kind than the list's rows is made
  one of theirs (a long in a list of int).
- The seven math actions and the C# operators: `Precision.Decimal` when nothing is said. `power` asks `Precision` only when a
  decimal and a double meet.
- `docs/modules/math.md`, the decider's pin for prompt C (three defaults).

**After the review** (`.bot/as-decimal/codeanalyzer/v1/report.md`)
- A typed list asked for another kind is re-tagged, so its rows are of that kind (`list/this.Generic.cs` `Create`).
- `ToDecimal()` asks for the written characters itself, for a binary float only; `Clr` calls it, for `decimal?` too.
- A hash by one algorithm asked for as another is refused; a digest that names none is of the kind asked for. `path` is
  left as it is: it would need a new line on the locked core.
- `Joined` answers what two numbers are calculated in, for the four operations, divide and power.
- `text.Clr`: a text with a comma is no decimal, double, float or half (`"1,50"` was 150).
- `Make` asks `Same` and `Is`; the guard on the name is gone, since a value made again in another kind has no history.

**Example**

```plang
- set %price% = 3.10 as decimal
- set %vat% = %price% * 0.24
/ 0.744, a decimal
```

**What's left**
- `DoublePlusDecimal_IsDecimal` and `ADecimalTimesADoubleIsADecimal` are red until the builder builds them again: a `.pr`
  holds the defaults it was built with (`Error`), so an app built before this keeps stopping on a mix until the step is rebuilt.
- `ANumberDeclaredDecimalIsWrittenAsWritten` is red until the test designer changes it: a text shows 3.10 as 3.1 (trailing
  zeros dropped, at most the culture's decimals), which stays.
- `./dev.sh full` on the last commit, then one review.
