# schema v14: 104, 111, 108 (3b4688f2d, 7aa82e9e4, 3f8b77c0f), and the gate for five commits

**Verdict: NEEDS WORK** (111 and 108; 104 holds). Probes and mutations in throwaway worktrees at 3f8b77c0f, made-up
values, no call to any service.

## 111: the ways out
Right for a list's row, a `$ref` into `$defs`, another file, `additionalProperties: false`, a field under `then` (adding it
where told works), and a schema object with no `properties` (`set default` works). A dict of one type raises nothing.

1. **A way that fails when followed** (medium, run). A list, or a text, inside a schema still gets the plain advice:

   | advice on | following `set default … to empty` |
   |---|---|
   | `%form.rows.nope%` | "cannot set '[nope]' on a list of 1" |
   | `%form.rows[5].a%` | "%rows[5]% holds nothing, so %rows[5].a% has nowhere to be written" |
   | `%form.k.nope%` (`k` a `string` field) | "a text can't hold an added member yet" |

   And the text's "or say what %form.k% has in a schema": it has one, and it says text.
2. **The file is named without its folder** (minor, run). `$ref: "sub/addr.schema.json"` says "add it to
   addr.schema.json". With an `addr.schema.json` beside the form too, following it changes nothing. `Path.Name` in
   `Unreached` (`variable/this.cs:172`); say the path as the program writes it.

## 108
The refused body is new only as `%!error.details.body%`: its text was already in the error's message, so no secret is shown
that wasn't.

3. **A body that isn't what it says stops the recovery step** (medium, run). `502`, `application/json`, an html page:
   `set %y% = %!error.details.body%` stops with `MaterializeFailed`, inside `on.error`. The comment says "one that isn't
   what its content type says is the text it is" (`http/code/Default.cs:566`). It isn't: `Decode` doesn't read, so
   `Success` is true and the fallback is never taken (no test fails without it). Either read it here and keep the text when
   it doesn't, or drop the sentence and the fallback.
4. **`application/problem+json` is bytes** (medium, run). The standard error body of an API (RFC 7807) is kept as binary:
   `%!error.details.body%` is base64, its fields can't be read. A `+json` type is json. It's `type.list.Mime`'s answer, so
   a good response has it too; here it's the case 108's details are for.
5. **The shape** (minor). `Decide` is six local functions closing over the context, the headers, the endpoint, the state
   and the model: that is one exchange with no type (`decider/exchange`: it holds them, `Ask`, `Halves`, `Send`). `Sum`
   adds two usage bags, which is the dict's to do.
6. Older, in a file the branch touches: `Default.cs` has `…Async` names (`ReadErrorResponseAsync`, `ReadLimitedBytesAsync`
   and others).

## 104
The five options stop before anything happens (run by the tests; mutated below). `goal/call.cs`'s early return is coming.

## 112 (4)
Stops on runtime2 too (a9fe0e380): backlog, not this branch's. The cause is in my message: `code/this.cs:118` replaces the
binding with the value alone when the write opened it, and drops what was added.

## Gate, at 3f8b77c0f
- C#: Modules 84 red, Wire 1, the rest green. New since stage 4: `S308j` (waits for Ingi) and `S804` (its test tightened).
  The rest are stage 5 to 8 rows, the golden's line and known ones.
- plang: 384, 375 pass, 3 fail (the known three), 5 stale, 1 skipped.
- Bench not run (decision 59).

## Mutations, the whole C# suite
Caught: `exists` asking `IsInitialized` only; `ask`, `set default`, `goal.call` and the terminal's `Clean` without their
new check; the usage sum; `says` taking the outer file.
**Survive:**
- the write's loop without the file alone (`make/this.cs:138`, `.Append([])`);
- the loop without the names of an answer's problems (`make/this.cs:149`), so a name a part refuses counts as named by
  nobody;
- the body's fallback (finding 3).

The first two are 112's lines: the fix should bring a test each.
