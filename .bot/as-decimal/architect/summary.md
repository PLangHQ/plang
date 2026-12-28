# as-decimal: the log

The plan is `plan/start.md`.

**Done, 2026-12-28**, once its full run is green. What is left over is in the backlog.

**Replaced decisions**

| Replaced | By | What changed |
|---|---|---|
| 6, a schema's decimal field from json fixed here if it's small | 9 | it wasn't small: from json a decimal is exact up to 15 digits |
| the plan's cause 2, that the set opens the literal too early | 9 | the number takes the written characters itself, and the set stays as it was |
| 9, the written characters for `as` alone | 15 | a calculation takes them too, so there is one decimal of a number |
| 14, `Clr` asks for the written digits | 15 | `ToDecimal` asks, and `Clr` calls it |
| the plan, that `2 ^ -1` stays as it is | 10 | a double, also where `Precision=decimal` gave a decimal |
| the plan, that 3.10 is written out as `3.10` | 12 | `3.1` in a text, as Ingi's rule for every number says |

| # | Decision | From |
|---|---|---|
| 1 | What a step declares as decimal is a decimal. A small branch of its own, before `db` | Ingi, 2026-12-28: "On the decimal issue, yes. Let's fix this. If it's defined as decimal, it should be decimal" |
| 2 | The same for every kind, not only decimal: `as` gives the kind it names, or an error that says why it can't | the architect, 2026-12-28: it's the same line of code, and the same promise |
| 3 | A literal is made from the characters the step wrote, never from the double they were read as | the architect, told to Ingi 2026-12-28 |
| 4 | A number that doesn't fit the kind stops (`3.5 as int`), where it stayed as it was without a word | follows from 2; number's own rule already for a text |
| 5 | An image is left as it is: `as image/png` on a gif stays a gif, and says so only when the step is strict. An image's kind is checked by `strict` today, and whether plain `as` should stop there too is a question of its own, for the backlog | the test designer's find; the architect, 2026-12-28 |
| 6 | A schema's decimal field given json gets the double the json was read as, so the last digits are lost before the field sees them (seen red, row 10). It's fixed here if it's small; if json has to be read another way for it, it comes to the architect first | the test designer's find; the architect, 2026-12-28 |
| 7 | **A decimal wins:** a decimal and a double in one calculation give a decimal, by the math actions and by the C# operators. Replaces the error (`PrecisionMixRequiresChoice`) as what happens when the step says nothing | Ingi, 2026-12-28: "Yes, decimal should win" |
| 8 | `Precision` stays, with its three choices, and a step may name another. Only what happens when it's left out changes | the architect, 2026-12-28 |
| 9 | **A decimal is made from the characters the number came from, when it still has them** in its history, as one written in a step does. In `number`, not in the set, so the order of the steps doesn't matter. Json's numbers keep none: a decimal from json is exact up to 15 digits, and the rest is in the backlog. Settles 6: not small, so not here. Replaces the plan's cause 2, that the set opens too early | the coder's question; the architect, 2026-12-28 |
| 10 | **`Precision` speaks only when a decimal and a double meet,** in `power` as in the other six. So a whole number to a negative exponent is a double whatever `Precision` says: `2 ^ -1` with `Precision=decimal` gave a decimal and now gives a double. Who wants a decimal makes the 2 one. The test of the cap beyond 64 gets a decimal base | the coder's question; the architect, 2026-12-28 |
| 11 | A number that doesn't fit the kind asked for is `NumberOutOfRange`, in plang's words, both for `as` and for a double beside a decimal (first `NumberTooLarge`, but `-5 as uint` ends there too) | the coder; the architect, 2026-12-28 |
| 12 | **A decimal in a text looks as any number does:** at most the culture's decimals, trailing zeros dropped, so 3.10 is written `3.1` and 0.744 `0.74`. Json and plang's own format write it whole. The plan said `3.10`, which was wrong | Ingi's rule, October 2026 (`app-systems` 453, 457); the coder's find; the architect, 2026-12-28 |
| 13 | The rows of a list are of the kind the list says: a whole number read as a long is an int in a `list of int`. The same promise as 2 | the coder's find; the architect, 2026-12-28 |
| 14 | The written digits are the number's own answer when it's asked for a decimal (`Clr`), so `Create` doesn't ask which kind it was handed | the architect's review, 2026-12-28 |
| 15 | A number gives one decimal, whoever asks: `as` and a calculation both take the written characters. Only a double or a float looks for them. Widens 9, which had only `as` | the codeanalyzer's finding 2; the architect, 2026-12-28 |
| 16 | A typed list declared another kind is a list of that kind. A `hash` declared another kind is refused, since one can't be made into the other, and a digest whose text names no algorithm is of the kind the step names. A `path` declared another scheme stays as it is: refusing it takes a new public line on `path` (`Takes`), locked core, for something hardly anybody writes | the codeanalyzer's findings 1 and 3; the architect, 2026-12-28 |
| 17 | A text with a comma is no number, for decimal, double and float as for the rest: `"1,50" as decimal` gave 150. Older than the branch, taken in because an amount goes wrong without a word. Whether a text is read by the culture is a question of its own, in the backlog | the codeanalyzer's find; the architect, 2026-12-28 |
| 18 | A row that doesn't fit its list is refused when it's read, not at `as`, which walks no rows | the codeanalyzer's question; the architect, 2026-12-28 |
