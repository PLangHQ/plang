# kept-values

A value that is saved or sent comes back as the value it was.

**Status:** done, 2026-12-28. Points 1 to 3 and row 8 are built; 4 (what is left of it), 5, 6 and 7 are in the backlog. The log, `../summary.md`, holds what was decided on the way, with what replaced what at its top. Cut out of the first `from-outside` plan, which comes later, so where the text below says what holds after it, that isn't there yet.

## What is built first (2026-12-28, on planghost)

Points 1 to 3 of "To look into", in C# only, by a coder and a codeanalyzer. Nothing else in this file is part of it.

- **First, run it again.** The four steps under "Why", the hash that doesn't match, and the address that ends in `.plang`: say for each what happens today. One that isn't there any more is reported and left alone.
- **Tests:** rows 1, 2, 3, 4, 6 and 7 below, all in C#, each seen red before the code. The plang tests are built later, by the builder.
- **The locked core** (CLAUDE.md): behaviour fixes and private changes only. If it takes a new member that others call, stop and ask, saying which and why.
- **Point 7 isn't part of it.** Who signed a value inside another is Ingi's to decide.
- `from-outside` isn't built. Where the text says what holds after it, read it as "not yet".

## Why

```plang
- read file 'order.json', write to %order%
- save %order% to 'kept.plang'
- read file 'kept.plang', write to %back%
- write out %back.total%
```

This writes nothing, with no error (the coder, run). The file was saved as its content under the name `file`, and a `file` is made from a path, so nothing comes of it when it is read. After `from-outside` it's an error that says a file can't come from another app, which is no better for the one who wrote these four steps.

And when the json happens to have a `path`, something does come of it: `{"path": "private-notes.txt"}`, sent by somebody, saved or sent on unopened and read back, is this app's own `private-notes.txt` (security v5, run). `from-outside` closes that for what is sent and for a `.plang` file, not for plang's own store and the app's own snapshots, which keep every type.

## The rule

**A file that is written in plang's format is opened first; what is written is the value, with its own type** (Ingi, 2026-12-28; decisions 5 to 9 in `../summary.md`, which replace what was built in v1 and v2 where they differ). It happens in plang's writer, at the edge. Saved in the format it already has, its bytes are copied.

**Content is never written under the name of what refers to it** (`from-outside` 10). What is written is the content, with the content's own type. A type that makes nothing of what it is handed says so: today such a value reads as empty.

**A csv file that was opened is a `table`, with no kind,** and it keeps its column names, with rows or without (10, 11, 15).

**A signature can be kept as a value.** Two are equal when they come from the same signing over the same content (16, 17). `verify` on one checks that signature itself, and never the one on the file around it (18). `verify` also opens a file that was just read (19).

## To look into

1. **What a file is written as.** Opened, it is written as its content under the type `file` (run); one nobody has opened, inside something bigger, as its path (by reading).
2. **`DataHashMismatch`.** A goal, a file or an identity sent honestly, by itself, is refused at the receiver (run). An identity may come in, so it has to work.
3. **An address that ends in `.plang`** fails with "cannot make a 'wire' from a text value" (run).
4. **Json lines nobody opened** come back wrong when kept: two lines as a list of one text from the store, and `DataHashMismatch` from a `.plang` file (the coder, run). Its kind is handed the quoted text where it needs the characters. The coder sees one private member on `source` for it. Look first at how unread json got by without one (`schema` 138), and whether any other format (csv, yaml) has the same.
5. **Json nested 32 to 64 deep** can be read, and once it is read it can't be saved to a `.plang` file, sent as plang or kept in the store (`ValueTooDeep`); a snapshot stops from 56 (the test designer, run). By the numbers each level of a read value takes two in plang's form, its row and what is in it. Unread it saves at every depth (`schema` 145). An error, and nothing is lost, but who sends it decides whether the program can save its run.
6. **Json held as a text with a lone surrogate** (half of a character pair) stops a save with .NET's own `ArgumentException` (the codeanalyzer, run). It should be plang's error, or be kept. First: can what is sent make one?
7. **Who signed a value inside another is lost when it is kept.** A program collects signed answers from others in a list. Neither plang's store nor a snapshot writes the signature of a value inside another (the coder, built by hand in C# and run). `Documentation/Runtime2/data-spec.md` (§ 16) still says that it is kept. First whether a program can hold such a value at all, then to Ingi: should `%answers[0]!signature%` still be there after a save?
8. **Which programs and tests** keep a path, a file or a goal in a `.plang` file. The plang tests found keep dicts and snapshots only.

1 to 3 are the branch. 4 to 7 are taken when they are small, and else go to the backlog.

## Tests

| # | What | Expected | Kind |
|---|---|---|---|
| 1 | the four steps above | the order's total | plang |
| 2 | a json file that was read, never opened: saved to a `.plang` file, sent as plang, by itself and in a dict; read back; the same after one field was read | the value that was in the file, its type the content's (`schema` 131: S520b's ten rows with a file) | C# |
| 3 | a text file and an image the same way | the text, the image | plang |
| 4 | a value whose type makes nothing of it, in plang's own form | an error that names the type, never empty | C# |
| 2b | what stands in `kept.plang` after a json file with an object, one with an array, an image and a text were saved | the type is `dict`, `list`, `image`, `text`, never `file` and never `item` of kind `json` | C# |
| 2c | `order.json` saved to `orders2.json`, never opened | the same bytes | C# |
| 5 | json lines, csv, yaml and a text, each read and never opened: kept in the store and in a snapshot, saved to a `.plang` file, sent as plang; read back | what was in the file, row by row | C# |
| 6 | `{"path": "private-notes.txt"}` in a json file nobody opened, and the same from an address: saved to a `.plang` file, kept in plang's store and in a snapshot, sent to a second app; read back and looked into | the dict `{path: …}`; no file opened, in either app (security v5) | C#, two apps |
| 7 | an identity sent by itself | arrives, the one it was | C#, two apps |
| 8 | a value of each type that may come in, saved to a `.plang` file and read back | the same value, the same type | plang |
