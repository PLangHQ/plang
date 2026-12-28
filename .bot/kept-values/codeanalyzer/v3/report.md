# kept-values — code review v3: PASS (at 013f20642)

Patterns: the value writes itself (`table`'s write in plang's format), one door (plang's writer opens content). **No blocking finding** in what was reviewed. `signature/this.cs` and `signing/verify.cs` wait for the coder's commit (decisions 18, 19); section below when it's in.

## Findings, none blocking

1. **Which views keep what refers to content is asked in the writer** (`wire/kind/plang/writer.cs:63-64`, `ReferenceEquals(View, View.Debug)` / `View.Snapshot`): the view's answer, asked outside it (pattern 12). A new view opens by default. Ingi ruled where the opening sits.
2. **A table's rows come in two shapes** (`table/serializer/Plang.cs`, `row[cell.Name] = cell`, a `Data`; `serializer/csv.cs`, a string). Round trips compare equal by probe; a reader of `Rows` in C# would meet both.

## `signature/this.cs` and `signing/verify.cs` (`013f20642`, decisions 18-20): PASS

`Check(context)` takes the signer's end, the hash and the math, and no nonce or window; `Covers` is the one hash-and-math under both checks; `verify` opens first.

- **`verify.cs:25`** is right. It has to tell "reading failed" from "a failed result that was signed" after the fact, since a second ask finds the value already failed, so asking "did it fail before the open" would fall through to the outer signature. Plainer by a name only: `var unread = bearer?.Peek().IsFinal == false;` then `if (bearer is { Success: false } && (unread || bearer.Signature == null))`.
- By reading, not blocking: on a signed message whose value is a signature, `verify %x%` and `%x.identity%` speak of the inner signer, `%x!signature.identity%` of the outer. As decision 18 has it; a developer mixing the two gets the wrong signer.
- Small: `Asked` beside `Asserted`; `Covers` reads as a yes/no and answers an error.

Seen red (one run, reverted): a kept signature ignoring its end, the hash not compared, the unreadable line off: 4 of 18 `KeptSignatureTests`.

## Found, not this branch's

- A `.plang` file read, saved to another and read again in one run answers `NonceReplay`, a plain dict too. Probed on this branch; the parent not run.
- A csv with two headers alike keeps one cell of the two, before and after a save.

## Probes

csv with alike, empty and differently-cased headers, a header alone, a short row, an empty cell, json and `%name%` in a cell: rows, headers and count the same after a save and a read. A signature over a file compares equal to the kept one after the file changes or goes (what was read is held).

## Tests seen red (reverted)

| Mutation (one run) | `KeptFileTests` |
|---|---|
| a dump and a paused run open content; `table` has no plang write of its own | 23 of 141: the dump and snapshot cases, the csv cases |

## Bench: a write and a save (no bench mode has them; a throwaway test, allocations per op, Release, against `7df73b0aa`)

| 100 rows | parent | branch |
|---|---|---|
| dict write / save | 536.8 / 571.7 KB | 536.8 / 571.7 KB |
| file (json) write / save | 270.2 / 304.9 KB | 270.2 / 304.9 KB |
| csv write / save | 469.6 / 502.8 KB | 460.0 / 489.9 KB |

Held memory flat over 1,000 writes. In Debug a write is 38 KB more (the bigger async state of `BeginRecord`), in Release nothing. Measured before the runtime2 merge; held re-read after it, flat.
