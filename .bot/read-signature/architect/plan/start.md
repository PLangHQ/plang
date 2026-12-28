# read-signature: a file just read says who signed it

**Status:** built, reviewed, tried by security and documented, 2026-12-28. What was decided on the way is in the log, `../summary.md`: decision 4 is not in this plan. Ingi: "Yes", to asking for `%config!signature.identity%` right after a read opening the file, so it always answers. The lighter way: tests first, one review at the end, and security reads it too, since signatures are touched.

## Why

A program that reads a signed file and wants to know who signed it gets nothing, until something else has used the value. The answer depends on what an unrelated step did before, and "empty" looks the same as "not signed". A program that asks "did Anna sign this?" gets a no for a file Anna did sign.

## What the developer sees

```plang
Start
- read file 'config.plang', write to %config%
- if %config!signature.identity% is %MyIdentity%, call Trusted
```

- **Today:** `Trusted` isn't called, though this app signed the file. With a `verify %config%` between the two steps it is.
- **After:** it's called. `%config!signature%` always says what the file says.

What goes with it:

- A copy (`set %same% = %config%`) says the same.
- A changed value names nobody: after `set %config.total% = 9`, `%config!signature%` is empty, also when nothing had used `%config%` before the change.
- A value from an address (`read https://…/config.plang`) answers too: asking fetches it, as any use does. A fetch that fails is that step's error, never "empty".
- A file that carries no signature (a `.json`) is empty, with no error.

## How it is now

- `path.file.Read` lands a `file` reference and hands it to its format to check (`PLang/app/type/item/path/file/this.Operations.cs`, `content.Type.kind.Check`). For plang's own format that decodes the file once and keeps it (`content.Decoded`), so the signature is known and checked already. Only the error is taken from it.
- The signature reaches the variable's Data when the value is opened (`content.Value`, `data.Carry(read)`).
- `%config!signature%` is answered by the `Property` hop from Data's own members (`PLang/app/type/item/variable/code/Property.cs`). `Signature` is one of them, it holds nothing yet, and the hop answers that. The value itself is never asked.

## The change

**The value answers.** Who signed a reference's content is a fact of the content, and the reference is the one that has it: `content` has its door for facts already (`Fact`), and the decoded Data holding the signature (`Decoded`). When Data's own `Signature` holds nothing, the reference is asked.

The shape is the coder's. What has to hold:

1. **Nothing is bound by asking.** `Decoded` is shared by all who ask, so a later use decodes nothing again and the nonce is counted once. The variable stays the reference it was: `%config!type%` says the same before and after (what it should say is a question of its own, for Ingi).
2. **Never through the value's history.** `%config!path%` on a changed value answers from the file it came from. A signature must not: it would name a signer for content they never signed.
3. **Only a reference's content is opened for it.** A raw text or json value that hasn't been read (`source`) is not opened or rendered because somebody asked who signed it. Its `Fact` opens it for any name, so a plain "ask the value when the member is empty" for every member is wrong. `!error`, `!snapshot` and the rest stay as they are.
4. **A refusal is the answer.** Content that can't be fetched or doesn't hold answers its own error, and it isn't kept on the variable: the next ask tries again.
5. **`data.Signature` itself stays as it is**, in C#. The plang writer reads it to choose between signing and sending the layer the value holds, and the cache's key, `verify` and `resume` read it too. Filling it at the read would change what goes out.
6. No new member on a locked surface (`data`, `item`, `kind`, `path`). If it can't be done without one, that comes to me first.

A file whose format carries no signature shouldn't be read from disk to say so, if that comes for free (a file's format is known by its name; an address's isn't until it answers).

## Tests

Seen red first, unless marked.

| # | Behaviour | Where |
|---|---|---|
| 1 | A signed file just read says who signed it | plang, `test/plan/read-signature/app/type/file/AFileJustRead_SaysWhoSignedIt.test.goal` |
| 2 | A copy of it does too | plang, same folder, `ACopyOfAFileJustRead_SaysWhoSignedIt` |
| 3 | A value changed right after the read names nobody (green today, and must stay so) | plang, same folder, `AChangedFile_NamesNobody` |
| 4 | Asking, then using, then `verify`: all three succeed, and the nonce is counted once | C# |
| 5 | `!type` is the same before and after asking | C#, green today |
| 6 | An address: asking fetches once, and a later use doesn't fetch again; a failed fetch is the ask's error, and the next ask succeeds | C# |
| 7 | A `.json` file answers empty, with no error | C#, green today |
| 8 | A raw text naming a variable that isn't set answers empty and stays usable once the variable is set | C#, green today |
| 9 | A file in a list (`%files[0]!signature.identity%`) answers | C# |
| 10 | A file whose value is itself a signature: `%kept!signature.identity%` is who signed the file, `%kept.identity%` the one inside, asked right after the read | C#, beside `KeptSignatureTests` |

`test/plan/read-signature/start.goal` lists 1 to 3. They're written in words and built by the builder.

## Docs

Two places say to ask after a `verify`, and both change: `docs/modules/signing.md` ("Ask for that one after `verify %kept%` …") and `doc/identity-and-signing.md` ("ask after something has used the value …").

## Not in this branch

- What `%config!type%` says before the file is used.
- Whether a value inside another keeps its signature through a save (`%answers[0]!signature%`).
