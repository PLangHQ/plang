# from-outside

What another plang app sends comes in with its types, and only the types that have said they may.

**Status:** a plan, nothing built (2026-12-26). Ingi went through it type by type and said yes; a small branch of its own after `schema`, before `option-read`. Plain json isn't part of it: that holds no types at all, and is fixed on `schema` (123, 126, 129). What was run: `.bot/schema/security/v4/result.md`.

## Why

```plang
- get https://friend.com/order, write to %answer%
- call %answer.next%
```

An answer in plang's own format says what each value is, and that's right: a number arrives as a number, a date as a date. But a goal is a type too, and so is a file. The friend's app can send a goal, and `call` runs its steps here, with this app's rights. It can send a `file` with only a path, and it's **this** app's file that is read and sent on. The signature doesn't help: it says who wrote the message, and any app's is taken.

The other direction loses data, and needs no other app (the coder, run on `schema`, 2026-12-26):

```plang
- read file 'order.json', write to %order%
- save %order% to 'kept.plang'
- read file 'kept.plang', write to %back%
- write out %back.total%
```

This writes nothing, with no error. The file was saved as its content under the name `file`, and a `file` is made from a path, so nothing comes of it when it is read.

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

**Lazy.** A type is asked when its value is read. Nothing walks an answer when it arrives.

## What the locked core gets

| | Ingi |
|---|---|
| `[In]` on a class. The attribute exists (`View.cs:968`), says it is for what arrives, and nothing uses it; today it can only stand on a property | yes, 2026-12-26: each type says it itself |

Nothing else is expected. Where the question is asked is the coder's shape, and it should be one place: where a row's type is read (`data/reader/this.cs`).

## To look into first

1. **What a file is written as.** Opened, it is written as its content under the type `file` (run); one nobody has opened, inside something bigger, as its path (by reading). What is written has to be the content, with the content's own type. And a type that makes nothing of what it is handed says so: today such a value reads as empty.
2. **`DataHashMismatch`.** A goal, a file or an identity sent honestly, by itself, is refused at the receiver today (run). An identity has the mark, so it has to work.
3. **An address that ends in `.plang`** fails with "cannot make a 'wire' from a text value" (run).
4. **Unread and passed on.** An answer nobody opened, kept in the store or in a snapshot: what was refused before must be refused after, though it's read from our own store then.
5. **Which programs and tests** keep a path, a file or a goal in a `.plang` file. The plang tests found keep dicts and snapshots only.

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
| 6 | every type plang has, sent by another app | in when it has the mark, refused when it hasn't. Walked over the app's types, so a new type is in it from its first day | C# |
| 7 | a value with each allowed type, saved to a `.plang` file and read back | the same value, the same type | plang |
| 8 | a goal kept in a `.plang` file and read back | stops, naming goal | plang |
| 9 | a message this app signed, sent back to it, with a `file` in it | refused as any other | C# |
| 10 | a snapshot saved by this app, in a `.plang` file, resumed | goes on, as today | plang |
| 11 | another app's snapshot, `call %snap.app…%` on a goal in it | stops | C# |
| 12 | an answer nobody opened, kept in a snapshot and resumed, then `call %answer.next%` | stops, as before the snapshot; the resume itself works | C# |
| 13 | a json file that was read, never opened: saved to a `.plang` file, sent as plang, by itself and in a dict; read back; the same after one field was read | the value that was in the file, its type the content's (`schema` 131: S520b's ten rows with a file) | C#, and the four steps above in plang |
| 14 | a text file and an image the same way | the text, the image | plang |
| 15 | a value whose type makes nothing of it, in plang's own form | an error that names the type, never empty | C# |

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
