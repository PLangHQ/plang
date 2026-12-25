# sensitive 84, 85, 86 (8020ba8c1, 8e7516d3e), run at 171639b7a: FAIL, on one line

## To fix
**1. The number `Holds` still reads variables** (`type/item/this.cs:469`, `row.Value()`). The same mistake 86 fixed in
the text one, twelve lines up. Run: `{"p": "%x%", "n": 5}`, `["%x%", 5]`, `{"p": "id %x%"}` and `{"p": {"q": "%x%"}}`,
opened, with `x = "41"`: "does it hold 41" answers True, so it read `x`. An unset one answers False.
`row.Peek()` as above, and a test beside 86's. The build doesn't reach it today by what I ran: a template value answers
a number from its text and `source.Holds(number)` returns before opening one that holds a variable. It is one method
call away (a `wire.Holds` for a number, the pair of the one 86 added).

## Your questions
- **`View.Option`: once on every path.** 400 runs each of a variable answering one of two values: `Parameter` 198,
  `Environment` 203, `Keep` 191, `Header` 210, `DefaultHeaders` 198 (at e7ec52ca4: 94 to 113).
- **A failure is not taken for an empty one.** A bad json file (`%cfg%`, `%cfg.a%`, inside a literal) and
  `%t.nosuch%` on a text stop with why, on all five. At e7ec52ca4 all of them ran or sent with the option left out.
  An unset variable stops as before. `%l.nosuch%` on a list, `""`, `false`: left out, as before.
- **New stops, all from silent or a C# cast:** `Header` / `DefaultHeaders` written as `[]`, `""`, `"abc"`, `5`,
  `false`, or a variable holding a list, sent no header before and now stop. That is what `Environment` did.
- **`dict.Create`'s null:** no caller found that relied on it. A container it doesn't take is returned before it is
  asked (`type/this.cs:392`); a leaf threw already, now with the reason. A variable declined as a dict is still what it
  was (read after). A secret given as a whole dict, nine ways: "cannot make a 'dict' from a sensitive value", none of
  its characters.
- **`DynamicData.Copy`:** nothing in production gets anything else, because nothing in production builds a
  `DynamicData`: only tests do (`data/this.cs:925`; the one other mention is `is data.DynamicData` in
  `variable/list/this.Snapshot.cs:25`). See below.

## For the architect
- A class only tests construct, in a file the branch touches: by "No runtime code for tests" it goes, with its tests.
  It is older than the branch and on `data`, a locked surface, so the call is yours. Not part of the FAIL.

## Small, seen on the way, not blocking
- `Keep={}`: "'System.Collections.Generic.Dictionary`2[…]' is no variable name", a C# type name in plang's error
  (`terminal/type/program/this.cs:95-98`; the same at e7ec52ca4).
- A bad file's error says `failed to read %%`: no variable name in it.
- `variable.set(…, Value=%l%, Type="dict")` on a list answers ok and stays a list (the same at e7ec52ca4).

## Run
- Sweep: 1 red of 3037 in Modules (the teaching file), with my probes in it; the other suites green.
- 60 sends for each of the 16 shapes: 0 had the secret out. The other v11 probes answer as they did.
- Bench (birth, request, ptest): bytes in band. The times are from load 23 and say nothing.
