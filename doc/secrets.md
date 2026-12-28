# Secrets

For someone writing a program. The question this page answers: what happens to a password or a key my program holds?

A secret is a `sensitive` value. You get one by asking secretly, and the keys plang holds for its own services (`%!llm.setting.key%`) are secrets already.

```plang
Start
- ask "password?" secretly, write to %password%
- write out %password%
```

Output: `****`.

## Shown, it is `****`

Whatever shows a value shows `****` for a secret: `write out`, debug output, an error, a trace, a snapshot, and a message to an llm. A text built from a secret is a secret too, shown with only the secret hidden: `"Bearer %key%"` shows as `Bearer ****`.

## Sent or saved, the step has to name it

A step that takes a value out of the program sends the real characters of a secret it names, and stops at a secret that is only inside something bigger.

```plang
Start
- ask "password?" secretly, write to %password%
- post https://x.com, body={"p": %password%}
```

The server gets the password: the step names it.

```plang
Start
- post https://x.com, body=%form%
```

With a secret in `%form.password%`, the step stops before anything is sent: `form.password is a secret, name it by itself` (`SecretInside`, 400). Write the body with the field named: `body={"user": %form.user%, "p": %form.password%}`.

The same rule holds for:

| Where the value goes | A secret the step names | A secret inside what the step names |
|---|---|---|
| A request: url, headers, body, upload | sent | stops |
| A file (`save`), or a url saved to | written as its characters | stops |
| A program: its parameters, environment and input | given | stops |
| A setting, such as `%!http.request.setting.defaultheaders%` | kept, and sent with each request | stops |

```plang
- set %!http.request.setting.defaultheaders% = {Authorization: "Bearer %key%"}
- set %!http.request.setting.defaultheaders% = %form%
```

The first is taken and the second stops.

A field a [schema](../Documentation/v0.2/schema.md#a-sensitive-field) marks `"format": "sensitive"` is a secret too.

## Where no secret goes

Three places stop at every secret, named or not, because the secret would be plain text there: `archive.pack`, a message or a call's arguments to a window's page, and the link between an app and the app it started (a call and its answer, both ways). One way stays open: what the outer app's own goal sends to the program it started with `terminal.send` is a program's input, so a secret that step names goes.

## Redirects

A request that is redirected takes a secret only to the origin the step named (the same scheme, host and port; `http` to `https` on the same host counts as the same). Towards another origin a header holding a secret is left out. A body holding a secret that would have to be sent again stops the step (`SecretRedirected`).

## What a step can ask of a secret

A secret answers whether it is empty and whether it is equal to another value. `hash` and `verify` take its characters, so a password can be checked against its stored hash (a secret given as the stored hash itself stops the step). Everything else about its letters stops the step: `contains`, `starts with`, `ends with`, `join`, `base64`, grouping and indexing by it, and `sign`. A secret has no order. `hash`, `verify` and `sign` of a value that only holds a secret stop and name the field.

```plang
- if %password% is %again%, write out "same"
- hash %password%, write to %hash%
```

A secret that arrives already hidden, holding `****`, can't be used: a step that needs its characters stops (`SecretHidden`). A real password with four stars in a row is refused for the same reason.

## What plang does not do

- **A saved `.plang` file is not masked when read back.** `save %password% to pw.plang` writes the characters, and `read pw.plang into %m%` followed by `write out %m%` shows them until something inside `%m%` is read. What is saved or sent from `%m%` before that carries them too.
- **A program plang starts gets plang's whole environment**, keys included. `with a clean environment` leaves it out of what the program is given, but on Linux the program can still read it from plang's process, so it is no wall.
- **A goal can read the environment** as a file, after one permission question.
- **The settings store holds a key as readable text.** See [keys](keys.md).
- **What a server or a program answers is not a secret.** A server that answers back what it was sent gives you plain text, and `write out %response%` shows the key.
- **A setting held in a variable is not checked.** After `set %s% = %!http.request.setting%`, `set %s.defaultheaders% = %form%` is taken, and the secret inside is sent.

## Tests

The behaviour on this page is covered by C# tests (`PLang.Tests/Modules/App/Modules/sensitive/`) and four goal tests in `test/plan/sensitive/`. The examples here were not built as programs.
