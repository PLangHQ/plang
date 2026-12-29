# file-in-text — coder

**Version:** v1, all three parts and the one evaluator, with the fixes from the branch's one review. The plan is `../architect/plan/start.md`; the decisions are in `../architect/summary.md`.

**The gate** on c348db40e: C# 12,054 with 1 red (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, known: the tests run as root), plang 562 with 561 passed and 1 skipped, live llm 13 of 13. What is left is the merge.

## What this is

A text showed a file's path until some step had used the file, and its content after. A folder was written as a list of its files. `if %path% exists` asked whether the variable was set, not whether the file was there. Now one line gives one answer, whatever ran before it.

## What was done

- **A text opens each value before it writes it** (`type/item/text/this.cs`, `Rendered`), as every other writer does. A file that can't be read stops the step with its own error.
- **A folder is its path** (`type/item/directory/this.cs`): in a text, written out, saved, in every view. `Listed`, `Open` and `Value` are gone; `contains` and `is empty` list for themselves. `path`'s `Create` takes a folder, so `list files in %dir%`, delete and copy work. `directory`'s `Create` takes the text it writes, so one kept in a `.plang` file reads back.
- **`exists` and `is set` are two actions:** `variable.exists` asks the value, `variable.defined` (new) whether the variable is set.
- **`Exists` on `item`** (new, Ingi's yes): yes by default. `content` (file and url), `directory` and an unread `image` ask their path. `source`, a value nobody has read, answers as what it reads into and keeps nothing; json content is a yes without being parsed. The value is never read to know, and a refusal is answered whole.
- **One evaluator:** `IEvaluator.Evaluate(op, left, right, context)` in place of three. `if`, `elseif`, `compare` and `assert.compare` ask it.

```
read 'a.txt', write to %c%
set %t% = "got: %c%"          →  got: HELLO        (was: got: /a.txt, until %c% was used)
write out "at %c!path%"       →  at /a.txt

variable.exists(Name=%path%)   is the file there?
variable.defined(Name=%path%)  is the variable set?
```

## After the review (`../codeanalyzer/v1/report.md`, passed)

- `Data.IsEmpty` no longer catches what a folder throws when it can't be listed: the catch left the variable failed, also once the folder was back.
- Four comments say what is so today.

## Worth knowing

- A path built from a file variable holds the file's content: `"%c%.bak"` is `HELLO.bak`. The path is `"%c!path%.bak"`.
- An error message that names a file variable shows its content, and the file's own error when it is gone.
- An evaluator an app has written for the old interface has to be written again.

## Left as it was

- A file given to an option that takes a path gives its content as the path (`copy %c% to 'b.txt'`).
- `file.exists` and a bare `if %path%` answer no when the path is refused; `variable.exists` answers the refusal.
- An `assert` on a value that can't be read leaves its variable failed, and a `set` whose text can't be rendered leaves the variable it writes failed.
- `%photo!path%` isn't there on an image made with `as image`; it is on one that was read.
- Two values of one folder aren't equal, and a folder compared with a text is an error.
