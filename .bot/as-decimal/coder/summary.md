# as-decimal — coder

**Version:** v1. Plan: `.bot/as-decimal/architect/plan/start.md` (decisions 1–10).

**What this is.** `set %price% = 3.10 as decimal` made a double, and a decimal beside a double stopped the calculation.
Now `as` gives the kind it names or an error saying why it can't, and a decimal wins over a double.

**What was done**
- `PLang/app/type/this.cs` `Make`: a value is held only when it is of the kind asked for; of another kind, its class's own
  `Create` makes it, and a decline is the answer.
- `PLang/app/type/item/number/this.cs`: asked for a decimal, `Create` takes the characters the number was read from (its
  history has them), else the value. `ToDecimal` refuses a double no decimal holds; a number too large for its kind is
  `NumberTooLarge`, in plang's words.
- `PLang/app/type/item/list/this.Generic.cs` `Element`: a row that is a number of another kind than the list's rows is made
  one of theirs (a long in a list of int).
- The seven math actions and the C# operators: `Precision.Decimal` when nothing is said. `power` asks `Precision` only when a
  decimal and a double meet.
- `docs/modules/math.md`, the decider's pin for prompt C (three defaults).

**Example**

```plang
- set %price% = 3.10 as decimal
- set %vat% = %price% * 0.24
/ 0.744, a decimal
```

**What's left**
- `DoublePlusDecimal_IsDecimal` and `ADecimalTimesADoubleIsADecimal` are red until the builder builds them again: a `.pr`
  holds the defaults it was built with (`Error`), so an app built before this keeps stopping on a mix until the step is rebuilt.
- `ANumberDeclaredDecimalIsWrittenAsWritten` is red: `%price%` is 3.10, but the text writer writes any number with trailing
  zeros dropped and at most the culture's decimals. The architect decides.
- `./dev.sh full` on the last commit, then one review.
