# as-decimal

A value a step declares as a kind is that kind.

**Status:** built, reviewed and documented, 2026-12-28. Ingi: "If it's defined as decimal, it should be decimal." The log, `../summary.md`, holds what was decided on the way, with what replaced what at its top. It goes in before `db`, which stores amounts.

**The lighter way:** small, no new member in the locked core, no permission or key touched. One review at the end.

## Why

```plang
- set %price% = 3.10 as decimal
```

`%price%` is a double, and nothing says so (run, 2026-12-28, on runtime2). The build understood the step: the `.pr` holds `3.10` and the type `number` of kind `decimal`. A double is approximate, so amounts added together drift, in a program that asked for exact ones. In quotes, `"3.10" as decimal`, it works.

## The rule

**`as` gives the kind it names, whatever the value was before, or an error that says why it can't.** A literal is made from the characters the step wrote, never from the double they were read as.

**A decimal wins** (Ingi, 2026-12-28: "Yes, decimal should win"). A decimal and a double in one calculation give a decimal, in either order. It stops today (`PrecisionMixRequiresChoice`), so without this the fix would break `%price% * 0.24`, since `0.24` written in a step is a double. A step may still say another way (`Precision`).

**The same for a list, a hash and a text with a comma** (13, 16, 17): the rows of a `list of int` are ints, a hash by one algorithm is none by another, and `"1,50"` is no number.

## What the developer sees

```plang
- set %price% = 3.10 as decimal
- write out %price%
/ 3.1: a text drops trailing zeros and shows at most the culture's decimals, for every number

- set %total% = 12345678901234567.89 as decimal
- write out %total%
/ 12345678901234567.89, where a double has lost the last digits

- set %vat% = %price% * 0.24
/ a decimal, 0.744 (in a text, 0.74)

- read file 'order.json', write to %order%
- set %amount% = %order.amount% as decimal
/ a decimal, also when the value comes from a variable
```

New to a developer, and to be in the docs: a number that doesn't fit the kind stops. `set %n% = 3.5 as int` stayed 3.5 without a word; now it says that a whole number is needed and to round it first (`FractionalToInteger`, plang's own rule already, for a text). A number written in the step is refused at build, one in a variable at run.

## Where it goes wrong (read, not run)

Two places, both needed:

1. **The type's birth answers in the class's place.** `PLang/app/type/this.cs`, `Make`, "a built leaf": a value of the same type that has a kind already is held as it is, whatever kind is declared. Each class's own `Create` knows what to do with a value of another kind: number builds it by the kind, text and binary are born again holding the declaration, duration and size hand it to the standard asked for. They are never asked. So it isn't only number: `%wait% as iso duration` should be the same bug.
2. **The number doesn't use the characters it came from.** The set opens the literal, which makes a double of it, and the double is what is converted. But the double still has the literal in its history, with the characters the step wrote (`source.Value` puts it there). Asked for a decimal, by `as` or in a calculation, the number takes those characters when it has them, else its value (`ToDecimal`). So it's one place, in `number`, and it doesn't matter whether something opened the variable first. The set and the build's check stay as they are (decision 9, the coder's find that the set is the wrong place).

By pattern (`Documentation/v0.2/obp-patterns.md`): one question, one answer, on the element ("what am I as this kind?" is the class's); and the value answers (the number knows what it came from, the set doesn't).

3. **The mix.** The seven math actions that take a `Precision` say `Error` when the step says nothing, and the C# operators on number do the same (`this.Operators.cs`). Both become a decimal: one rule, wherever two numbers meet.

## Watch for

- A value that already is the declared kind stays the same object: nothing read, nothing copied.
- **`Precision` speaks only when a decimal and a double meet,** in `power` too (decision 10). `2 ^ -1`, with no decimal in it, is a double whatever `Precision` says. A decimal raised to a fraction (`%rate% ^ 0.5`) goes through a double, and its answer is a decimal.
- A double that no decimal can hold (NaN, infinite, too large) stops the calculation with plang's own error.
- The error for a step that asks to be stopped names a setting, `math.number.precision`: say only what exists.
- An action's option that declares a kind goes through the same birth. An option given a number of another kind may now be converted, or refused where it passed. The sweep says; a red test there comes to the architect before it's changed.
- `%x% is decimal` asks whether a number fits a kind, and stays as it is.
- **Json's numbers keep no characters.** Json makes a double at once, so a decimal made from one is exact up to 15 digits and no further. That is left as it is: keeping the characters would cost memory for every such number in a big file (decision 9).
- The error is plang's, with a key, also for a number too large for a decimal: never .NET's own.

## Tests

| # | What | Expected | Kind |
|---|---|---|---|
| 1 | `set %price% = 3.10 as decimal` | kind `decimal`; in a text, `3.1` | plang |
| 2 | `0.1` and `0.2`, each `as decimal`, added | written out, `0.3` (compared as text: two numbers compare at 15 digits, so a double passes) | plang |
| 3 | `12345678901234567.89 as decimal` | every digit | plang |
| 4 | a whole number, `5 as decimal` | kind `decimal` | plang |
| 5 | a variable that holds `3.10`, `as decimal` | kind `decimal` | plang |
| 6 | a variable that holds `3.5`, `as int` | stops with `FractionalToInteger`; the variable it would set isn't set | plang |
| 7 | a variable that holds `30s`, `as iso duration`; one that holds a size, in the other standard | written in the standard asked for | plang |
| 8 | the step of 1 run twice, in one run and in two | a decimal both times, from the same characters | C# |
| 9 | a literal too large for a decimal, and `3.5 as int` as a literal | refused at build with plang's own error; the same at run from a variable | C# |
| 10 | a schema's field declared decimal: given json, given a variable that holds a double | a decimal of the same value (from json exact up to 15 digits) | C# |
| 10b | `set %raw% = 12345678901234567.89`, then `%raw% as decimal`, with an `if %raw%` between them and without | every digit, both times | C# |
| 11 | each type that has kinds (number, text, binary, base64, duration, size, choice; not image, decision 5): a value of one kind declared another | what its class makes of it, or its error; never the old kind without a word | C# |
| 12 | a value already of the declared kind | the same object | C# |
| 13 | `%price%` as in 1, `set %vat% = %price% * 0.24` | kind `decimal`, equals 0.744 | plang |
| 14 | a decimal and a double, in both orders: add, subtract, multiply, divide, modulo, by the actions and by the C# operators | a decimal, exact; with `Precision=double` a double, with `Precision=error` it stops | C# |
| 15 | a decimal with NaN, an infinite and a too large double | plang's own error | C# |
| 16 | power: a decimal to a whole, a negative and a fractional exponent; `2 ^ -1`, with nothing said and with `Precision=decimal` | a decimal; a double both times | C# |

**Tests that change** (the architect's ruling, for Ingi's rule above): `test/module/math/DoublePlusDecimal_Errors` becomes `DoublePlusDecimal_IsDecimal` (1.5 and 0.1 are 1.6, a decimal); in C#, `NumberArithmeticTests.DoublePlusDecimal_RaisesExplicitCastError`, the mix in `Cut5_NumberTowerRoundTrip`, and `NumberOps`' two defaults. No other.

**Docs:** `docs/modules/math.md` says that a double wins, which was never so in this runtime: a decimal wins. And that `as` stops when the number doesn't fit.
