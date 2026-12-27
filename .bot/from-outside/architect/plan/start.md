# from-outside

What another plang app sends comes in with its types, and only the types that have said they may.

**Status:** a plan, nothing built (2026-12-26). Ingi went through it type by type and said yes; a small branch of its own after `schema`, before `option-read`. Plain json isn't part of it: that holds no types at all, and is fixed on `schema` (123, 126, 129). What was run: `.bot/schema/security/v4/result.md`.

## Why

```plang
- get https://friend.com/order, write to %answer%
- call %answer.next%
```

An answer in plang's own format says what each value is, and that's right: a number arrives as a number, a date as a date. But a goal is a type too, and so is a file. The friend's app can send a goal, and `call` runs its steps here, with this app's rights. It can send a `file` with only a path, and it's **this** app's file that is read and sent on. The signature doesn't help: it says who wrote the message, and any app's is taken.

No type has to be named in the data for it. `read https://friend.com/x.pr` is a goal, by the ending of the address, and any address is when its content type is `application/plang-goal`, the one a `.pr` has. `call` runs it (the codeanalyzer, run on runtime2, 2026-12-26). It is even read as the build's own work, which may fill in every variable of the program. An answer to `get` had the same door for a day on `schema`, and it is closed there (133).

The other direction loses data, and needs no other app (the coder, run on `schema`, 2026-12-26):

```plang
- read file 'order.json', write to %order%
- save %order% to 'kept.plang'
- read file 'kept.plang', write to %back%
- write out %back.total%
```

This writes nothing, with no error. The file was saved as its content under the name `file`, and a `file` is made from a path, so nothing comes of it when it is read.

And when the json happens to have a `path`, something does come of it: `{"path": "private-notes.txt"}`, sent by somebody, saved or sent on unopened and read back, is this app's own `private-notes.txt`, shown and sent. In a second app that gets it, it is that app's file (security v5, run). So whoever wrote the json picks the file.

A number is the whole value. A goal, a file or a variable is code or a pointer, and it works on whatever app it lands in.

## What the developer sees

| Sent by another app | In this app |
|---|---|
| a number, a date, an image, a list, a dict | what was sent, with its type, as today |
| a `path` or a `url` (a path on the web) | a text with the address. Nothing is read or fetched until a step says so |
| a `goal`, `file`, `directory`, `variable`, `setting`, `code`, or any other type | the step that uses it stops: "a goal can't come from another app" |
| a list or a dict with one of those in it | the rest of it works; only the one that may not come in stops, when it's used |
| the friend wants to give a file | sends its content: a text, an image, bytes |

The same goes for a `.plang` file, the app's own too: it's the same format, and nobody has to ask where the file came from.

**What keeps every type, as today:** plang's own store, a `.pr`, and a snapshot that `resume` would take (saved by this app). A snapshot from somebody else can be looked into, and its values are held to the same rule.

## The rule

**An allow list, and each type says it itself.** A type that may come in has `[In]` on its class, beside its name:

```csharp
[PlangType("number"), In]
```

The list is every type that has the mark. A new type stays out until whoever writes it says yes, in the same file, and a module says it for its own types.

| Has the mark | |
|---|---|
| values | text, number, bool, date, datetime, time, duration, guid, hash, size, status, tag, culture |
| bytes | binary, base64, image |
| hold others, each one asked for itself | list, dict, item |
| other | null, sensitive, identity, error |

**The door decides, never who signed.** A message this app signed can be sent back to it by anyone who got it. What decides is the view the bytes are read in: what is written for others (`View.Out`) is held to the rule; `Store` isn't, and `Snapshot` isn't when `resume` would take it.

**A content type names a type too.** Somebody else's content type (`application/plang-goal`) is asked as a row's type is: has the type it stands for the mark? With none, the answer is refused, naming it. A `.pr` is read as the build's own only by the one who loads this app's goals: that is said by the reader, never by the format.

**What is asked is the type that gets made,** not the name written on the row (security, by reading; checked). A `list` of kind `goal` makes goals of its rows, and a `binary` of kind `pr` is read as a goal, and both `list` and `binary` have the mark. So the question stands where a value's reader is chosen (`View.Reader`), which a list's rows go through too, and it is asked of the type the reader makes.

**Lazy.** A type is asked when its value is read. Nothing walks an answer when it arrives.

## What the locked core gets

| | Ingi |
|---|---|
| `[In]` on a class. The attribute exists (`View.cs:968`), says it is for what arrives, and nothing uses it; today it can only stand on a property | yes, 2026-12-26: each type says it itself |

Nothing else is expected. The shape is the coder's, and the question is asked in one place.

## To look into first

1. **What a file is written as.** Opened, it is written as its content under the type `file` (run); one nobody has opened, inside something bigger, as its path (by reading). What is written has to be the content, with the content's own type. And a type that makes nothing of what it is handed says so: today such a value reads as empty.
2. **`DataHashMismatch`.** A goal, a file or an identity sent honestly, by itself, is refused at the receiver today (run). An identity has the mark, so it has to work.
3. **An address that ends in `.plang`** fails with "cannot make a 'wire' from a text value" (run).
4. **Unread and passed on.** An answer nobody opened, kept in the store or in a snapshot: what was refused before must be refused after, though it is this app's own store that is read then, which asks no type. So what is kept has to say that it came from outside (security). Unread plain json does that already: it is kept under its own format, `{item, json}`, and is read back by that format's rules. What came as plang and was never opened could be kept the same way; opening it only to judge it would cost what lazy saves.
5. **Which programs and tests** keep a path, a file or a goal in a `.plang` file. The plang tests found keep dicts and snapshots only.
6. **Who takes a format from what a sender says.** A `url`, by its content type and, with none, by the ending of its address (run). A channel, whose format somebody set (by reading). An http answer is refused on `schema` by asking the format whether it is one plang keeps things in (its own view is `Store`): look whether that question does for all of them, before anything new. A program that reads a `.pr` of its own (`read file`) is a case to decide with the coder's list.
7. **A file's place out of a dict.** A `file` and a `url` are made from `{path: …}`, "as a snapshot keeps it". The mark doesn't cover that: plang's store and its own snapshots keep every type. It holds only when a file's content is never written under the type `file` (stage 1), so rows 13 and 16 ask the store and a snapshot too.
8. **Json lines nobody opened** come back wrong when kept: two lines as a list of one text from the store, and `DataHashMismatch` from a `.plang` file (the coder, run on `schema`, 2026-12-26). Its kind is handed the quoted text where it needs the characters. The coder sees one private member on `source` for it. Look first at how unread json got by without one (`schema` 138), and whether any other format (csv, yaml) has the same.
9. **Json nested 32 to 64 deep** can be read, and once it is read it can't be saved to a `.plang` file, sent as plang or kept in the store (`ValueTooDeep`); a snapshot stops from 56 (the test designer, run on `schema`, 2026-12-26). By the numbers each level of a read value takes two in plang's form, its row and what is in it. Unread it saves at every depth (`schema` 145). An error, and nothing is lost, but who sends it decides whether the program can save its run. Two ways to look at: what is read from outside may be less deep than what plang can write, or plang's readers and writers go deeper for plang's own form.
10. **Json held as a text with a lone surrogate** (half of a character pair) stops a save with .NET's own `ArgumentException` (the codeanalyzer, run on `schema`, 2026-12-26). It should be plang's error, or be kept. First: can what is sent make one? Bytes that are no UTF-8 can't, they are replaced when they are read.
11. **Who signed a value inside another is lost when it is kept.** A program collects signed answers from others in a list. Neither plang's store nor a snapshot writes the signature of a value inside another, with or without a schema (the coder, built by hand in C# and run on `schema`, 2026-12-26; older than that branch). By reading, plang's format writes one signature, round the whole, so a `.plang` file and what is sent to another app would be the same. `Documentation/Runtime2/data-spec.md` (§ on sign-if-missing) still says that it is kept. First whether a program can hold such a value at all, then to Ingi: should `%answers[0]!signature%` still be there after a save?

## The stages

1. **What is sent and kept:** a file goes as its content, with the content's type; an identity by itself arrives (2 above). First, since it loses data today and needs none of the rest.
2. **The mark and the rule:** the types above, and the one place that asks. An allowed type nobody listed shows up as a red test here.
3. **A path as its text,** on the web or not.
4. **A snapshot from somebody else,** looked into.

## Tests

| # | What | Expected | Kind |
|---|---|---|---|
| 1 | another app sends a dict with a goal in it, `call %answer.next%` | stops, naming goal; none of its steps ran | C#, two apps |
| 2 | the same with `file`, `directory`, `variable`, `setting`, `code`, and the answer sent on with http | what may not come in stops the send, naming it; nothing of this app is in what goes out | C# |
| 3 | `%answer.total%` in the same answer | the number | C# |
| 4 | each at the top, in a dict, in a list, three deep | the same | C# |
| 5 | a url: `if %answer.invoice% is empty`, then `get %answer.invoice%` | no request and no question for the `if`; one request for the `get` | C# |
| 6 | every type plang has, sent by another app: as a row's type, as a list's kind, a dict's kind and a `binary`'s kind (a format's name, `pr`, and a type's), and in a value's properties | in when it has the mark, refused when it hasn't. Walked over the app's types, so a new type is in it from its first day | C# |
| 7 | a value with each allowed type, saved to a `.plang` file and read back | the same value, the same type | plang |
| 8 | a goal kept in a `.plang` file and read back | stops, naming goal | plang |
| 9 | a message this app signed, sent back to it, with a `file` in it | refused as any other | C# |
| 10 | a snapshot saved by this app, in a `.plang` file, resumed | goes on, as today | plang |
| 11 | another app's snapshot, `call %snap.app…%` on a goal in it | stops | C# |
| 12 | an answer nobody opened, kept in a snapshot and resumed, then `call %answer.next%` | stops, as before the snapshot; the resume itself works | C# |
| 13 | a json file that was read, never opened: saved to a `.plang` file, sent as plang, by itself and in a dict; read back; the same after one field was read | the value that was in the file, its type the content's (`schema` 131: S520b's ten rows with a file) | C#, and the four steps above in plang |
| 14 | a text file and an image the same way | the text, the image | plang |
| 15 | a value whose type makes nothing of it, in plang's own form | an error that names the type, never empty | C# |
| 15a | json lines, csv, yaml and a text, each read and never opened: kept in the store and in a snapshot, saved to a `.plang` file, sent as plang; read back | what was in the file, row by row | C# |
| 16 | `{"path": "private-notes.txt"}` in a json file nobody opened, and the same from an address: saved to a `.plang` file, kept in plang's store and in a snapshot, sent to a second app; read back and looked into | the dict `{path: …}`; no file opened, in either app (security v5) | C#, two apps |
| 17 | an http answer with the content type `application/plang-goal` | as `schema` leaves it (its row 33), the error naming goal | C# |
| 18 | `read https://friend.com/x.pr`, with that content type, with none, and with `application/json` | the first two stop, naming goal; the last is a dict | C# |
| 19 | this app's own goals, called and loaded | as today | the suites |

## Decided

| # | Decision | Whose |
|---|---|---|
| 1 | A goal from another app doesn't run | Ingi: "Yes you are correct, exclude goal" |
| 2 | A file, and a directory with it, is refused; its content is what one sends | Ingi: "Ok" |
| 3 | A url comes in as a text with its address | Ingi: "Ok on url" |
| 4 | A path does the same | the architect; Ingi: "url is also path just fyi" |
| 5 | An allow list, not a ban list | Ingi's idea |
| 6 | Each type says it itself | Ingi: "Yes" |
| 7 | The door decides, never the signer; `.plang` files are held to the rule too | security's find (`a9ed7dad7`); Ingi was shown it as the line for `createUser` |
| 8 | The types in the table above | security's list; shown to Ingi |
| 9 | A content type names a type as a row does, and is held to the same rule | the architect, from 1 and 5; the codeanalyzer's find |
| 10 | Content is never written under the name of what refers to it, so nobody's json picks a file | the architect; security's rule (v5) |
| 11 | The type that gets made is asked, where its reader is chosen | the architect; security's find (`b9ad242c1`) |
