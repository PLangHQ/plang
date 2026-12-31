# A secret, and what a sender must do

For someone writing a module or changing the runtime. What a program sees is in [`doc/secrets.md`](../../doc/secrets.md).

A secret is `type/item/sensitive`. It writes itself by handing itself to the writer (`IWriter.Sensitive`), and the writer's view decides what comes out. Nothing else has to know it is there: a value holding a secret, at any depth, is judged by the same write.

## The views

| View | A secret named by the step | A secret inside what is written | Who writes in it |
|---|---|---|---|
| `Store` | characters | characters | plang's own store, a `.pr` |
| `Out` | `****` | `****` | what is shown: `write out`, an error, an llm message |
| `Debug` | `****` | `****` | a dump |
| `Snapshot` | null | null | a run's state at rest |
| `Use` | stops | stops | a step that uses a value (hash, sign, a text's letters), and one that puts it where a secret can't stay one: an archive, a window's page, the link between two apps |
| `Send` | characters | stops | a request, a file, a program, a setting |

`Use` and `Send` stop with `SecretInside` (400), naming the field (`form.users[0].password`).

## What a sender must do

A module that takes a value out of the program writes it for `View.Send`. A sender that doesn't writes it in `View.Out`, sends `****`, and nothing says so.

- **Through a format** (`kind.Encode(stream, data, context, View.Send, …)`): the format judges the value itself. This is the way for a module loaded from a dll, since judging is internal.
- **Inside plang's assembly**, where the bytes are made some other way: ask the view to judge, then write the Data it answers with, in the view it answers with, and never read the slot again. A variable may answer another value the next time.

```csharp
var (judged, view) = await global::app.View.Send.Judge(action.Body, action.Context);
// write `judged` in `view`
```

- **A step's option** that goes out (a header, a program's parameter) is read with `View.Send.Option`, which reads it once; a place that takes only text asks `view.Text(data, context)`.

`View.Send` by itself stops at every secret. Only the view `Judge` answers writes the characters of the secrets the step named, so a format that writes in `Send` without judging stops with an error rather than sending a secret.

"Named" means a variable the step wrote holds the secret itself (`{password: %password%}`, `"key=%password%"`, `%form.password%`). `%form%` with a secret inside doesn't name it.

A stream channel shows: a secret written to one is `****`. The file channel sends.

## Using a value

Code that works with a value's text asks the value's letters (`item.Letters`), never `ToString()`: a secret answers `ToString()` with `****`, so two different passwords would read as one. `Letters` stops at a secret.

A secret's characters are `Characters`, internal. A hidden secret (its characters hold `****`) stops with `SecretHidden` when its characters are needed.

A stored hash made of `****` rather than of a secret's characters doesn't verify, and is made again.

## Encrypted

A value closed for a friend or with a password leaves the app, so `encrypt` judges it for `View.Send` first: a secret the step names goes in, one inside something bigger stops the step. What is closed with the app's own key is written as the store writes it, secrets and all. A dump shows how a value was encrypted and nothing of what is in it. A password is `[Sensitive]` on the step's option and is never saved with the setting. See [`encryption.md`](encryption.md).

What a value came encrypted with (`!encryption`) is no part of what a signature covers, as its name isn't: it says how this app holds the value.

## Unread bytes

Bytes nobody has read are pasted into a write only when the view takes them as they stand (`View.Pastes`): a write for others pastes them only when no secret is in them, else reads them so the value shows the mask.
