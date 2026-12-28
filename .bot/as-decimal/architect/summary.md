# as-decimal: the log

The plan is `plan/start.md`.

| # | Decision | From |
|---|---|---|
| 1 | What a step declares as decimal is a decimal. A small branch of its own, before `db` | Ingi, 2026-12-28: "On the decimal issue, yes. Let's fix this. If it's defined as decimal, it should be decimal" |
| 2 | The same for every kind, not only decimal: `as` gives the kind it names, or an error that says why it can't | the architect, 2026-12-28: it's the same line of code, and the same promise |
| 3 | A literal is made from the characters the step wrote, never from the double they were read as | the architect, told to Ingi 2026-12-28 |
| 4 | A number that doesn't fit the kind stops (`3.5 as int`), where it stayed as it was without a word | follows from 2; number's own rule already for a text |

## Open

- A decimal and a double in one calculation: a decimal wins, or an error as today? Ingi's.
