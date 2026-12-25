# sensitive: the coder's summary

**Covers:** stages 0, 1a, 1d, 1c, 1b, and the codeanalyzer's findings v1 to v3. Plan: `../architect/plan/start.md`; tests: `../test-designer/tests.md`.

## What this is

A secret (`sensitive`) kept in plang's store came out with its real characters when it was written on before anything opened it: its unread bytes were pasted into whatever was being written.

## What was done (stage 0)

- `PLang/app/type/item/wire/this.cs`: `Stands(view)` says whether an unread slice is pasted: only into a write for the view its bytes were written for. Otherwise it is read and the value writes itself. A type with a view of its own (a snapshot) is written in that view, whoever the write is for. A slice that doesn't read as its type fails the write with `MaterializeFailed`.
- `wire/text.cs`: formal writes the characters only of the build's own text; any other text is read first.
- `wire/template.cs`: a template is always written as written; the view renders it where it is used.
- `goal/this.Item.cs`, `goal/step/action/formal/reader.cs`: a `.pr`'s bytes, and the build's own answer, are read as the store's (`View.Store`); they were labelled as written for others.

```csharp
else if (Stands(writer.View)) writer.Raw((string)Raw);
else await Write((global::app.type.format.IWriter)writer);
```

## Stage 1a: a secret by itself

`type/item/sensitive/this.cs` answers for itself: its bytes are its characters (`Pour`), it is equal by them, exactly and in constant time (`Order`), `contains` stops, and one whose characters hold `****` is hidden (`IsHidden`) and stops. `crypto/type/hash/this.cs` `IsMask`: a hash made from the mask, which `verify` refuses.

## Stage 1d: a text built from a secret

- `text/writer.cs` answers what it wrote (`Answer`), so `text/this.cs` `Rendered` answers a `sensitive` holding the whole characters and what it shows (`Hello Jón, your code is ****`). `source.cs`: a declared text that renders to a secret is that secret.
- `IWriter.Sensitive(secret)` hands a writer the secret itself (decision 25). `****` is on `sensitive`, still also in `View` for a `[Masked]` member (`item/this.cs`).
- What is only shown (throw's message and fix, ask's question, an assert's message) writes itself as text for others. An assert's message now fills its variables.
- A step that takes a text and is given a built secret stops until stage 2.

## Stage 1c: the keys are secrets

- `llm/setting/IKey.cs`, `llm/setting/this.cs`, `llm/decider.setting.cs`: `Key` is a `sensitive`, born in the constructor with the environment's key. A key of `****` counts as none, so the user is asked.
- `llm/code/Live.cs`, `llm/code/TypeSafe.cs`: the header takes the key's characters.
- `identity/type/identity.cs`, `identity/code/Default.cs`: `Secret` is a `sensitive`; the signer is handed its characters as a text, at the call.
- A row keeps its form, the key a plain string, so rows saved before still read (`SensitiveKeyTests`, `IdentityRowTests`).
- The builder's prompt says `key: sensitive` where it said `key: text` (pin moved, decision 28).

## A property keeps its type (31)

`type.IsToken`: a property is written bare only when its token says its type (text, number, bool, null); a datetime, bytes or a secret keeps its row. Before, a secret kept as a property came back from the store as a text and was sent in clear.

## Stage 1b: a value with a secret inside, and a value's letters

- `View.Use` writes a value that a step uses: it writes as `Out` does, but stops at a secret and names the field (`form.users[0].password is a secret, name it by itself`). Hash, sign, base64 and a template's filters write in it.
- `item.Letters(context)`: what a step that works with a value's text asks. A secret stops, and so does a dict or list holding one. Asked by startswith, endswith, contains, `list.join`, a group's field, an index (read, slot, set) and a signature's contracts (at the sign and at the verify).
- `ui/code/Fluid.cs`: a shown secret is `****` and the page is then a secret itself; a filter or an index that takes a secret stops the render; so does one written into a json template. A template that asked a secret's liquid type used to recurse until the process died.

## Stage 1b, the second round (56)

- `View.Look(value, context)`: whether a view takes all that is in a value: written once for it, nothing kept. A dict's and a list's `Letters` ask it, and so does the check of an unread slice. Every other value answers its `ToString()`.
- A secret asked for its letters throws `InsideException`, as one met in a write does, so there is one error (`SecretInside`), whose words fit a question, a join, a key and a contract. `SecretAsked` is gone.
- `separator.Create` asks text to make itself of the value first, so a secret or a dict is refused as a text option refuses it.
- A query's field (`group`, `order`, `where`) is kept as written and read as a text where the query runs. A `where` field written as a variable works now; before, it was looked up as the literal `%name%`.
- `directory.Contains` asks the needle's letters. `list.Words` and `list.Group` answer the error of an element that couldn't be read; before, it was an empty text.
- `identity.Sign` reads the contracts in their own place: a secret there is `SecretInContract`, never said to be in the data.
- `ui/code/Fluid.cs`: the page answers what it is (`Page.Answer`); a filter stopped by a secret says that `{{ form }}` shows it.
- The variable is named by hash and sign only: no one place knows it for the others.

## Found, not fixed

A dict or list read from the store holds the signature the store made over its own bytes. Sent on to another plang unopened, it was accepted before; now it is refused (`DataHashMismatch`), as it already was when opened first. The receiver refuses, so it fails closed. The architect decides (sign again for the new view?).

## Stage 2, part 1: `View.Send` and `Pastes` (46 to 48, 51, 52, 57 to 59)

- `View.Send`: what a step sends. Every encode asks `view.Judge(data)` first: each variable the step wrote may be a secret itself (sent whole), and none may hold one (stops, names the field). A value naming no variable is judged as one. A secret in a property stops.
- `View.Pastes(slice, context)` says whether unread bytes are written as they stand, in place of `Bytes`, `Check` and `Stands`' comparison. In `Out` they are looked into first: one with a secret is read and shows `****`; one that can't be read is the write's error.
- `View.Sent`: the view a message that arrived is held to its signature in, by its characters. As the mask, a changed secret would pass.
- An unread slice's `ToString()` is its type. A dict's and a list's `Letters` are made of their parts' letters, each read, so `Look` is only `Pastes`' and `Send`'s.
- A required option nobody gave is `MissingRequiredProperty`, from the generated `Resolve` (`Emission/Property/Data/this.cs`).

## Stage 2, part 2: `Send` fails closed, the senders, the stops, the llm message (20, 30, 39, 41, 45, 49, 53, 60 to 64)

- `View.Send` stops at every secret, as `Use` does; `Judge(data, context)` answers the view to write in, and only a judged value is written with its named secrets whole. A format that never asks sends none.
- `View.Arrived` (in place of the arriving half of `Sent`): what a message that came is hashed in, each secret as it came, `****` too. An added property that is a secret stops a send (`name.pin`).
- `View.Entry`: a null in a list or dict is written `null`; as a record with no type it read back as a dict.
- `View.Text(data, context)`: a value for a place that takes only text (a url, a header, an argument, an environment variable, a form field). Each sender asks it in `View.Send`; none has a check of its own.
- `http/IAddressed.Target()` answers the url and how it shows, read once; `code/Default.cs` keeps the shown url and headers in the request's options, for `!Url` and `!RequestHeaders`. The step's own headers are judged whole, a setting's entry by entry.
- A request's body is written as the file channel writes a file: judged, opened, encoded in the view it got (105). A program's stdin is written by `process.Send` and `program.Run`, judged there. A program's pipe is a channel like any other (`****`): no step can write to it.
- An archive, a window's page, and the link between two apps are written in `View.Use`, which stops at every secret (105, Ingi: no view of their own). A stop in `Use` says `form.password is a secret, and this step can't use a value that holds one`; only a send says `name it by itself` (106). Over the link and to a page the error names the field without the variable (`password`).
- `llm/query.cs` `Messages`: a content that is a dict, a list, a file or a secret becomes a text once, in `View.Out`.

## Left

Not run: the bench, the live llm.

- The answer the shell sends its host (`screen/display/this.cs` `Called`) is written in `View.Use` and has no test: it needs a display. The host's answer back is written by the host's own goal, not here.
- Backlog, on runtime2 too: a property set right after its variable (`set %x% = …`, `set %x.y% = …`) is lost the first time; a text saved to a name with no extension fails (`NoEncoder`).

## Stage 2, part 3: the reviews v7 and v8 (66 to 76)

- **What is judged is what is written (66, 70, 73).** `View.Judge(data, context)` answers the Data to write and the view to write it in. `Send` settles the value once and writes it in a view of that one send (`sent`), which holds the secrets the step named, by reference, and stops at any other. There is no look before a send: the write is the check. Every sender writes the Data that `Judge` answered, never the one it had.
- **All or nothing.** json, plang, jsonl and text make the whole message before any of it reaches a file, a request or a program.
- **plang's bytes go into plang only (72).** In json and jsonl a received slice is read and its value writes itself, so a `.json` file is plain json. A template and a snapshot are still pasted (`wire/this.cs`).
- **A relay (67).** `look.IsPlain` reads a slice's type names, and a slice that can't hold a secret isn't read into values. 2,000 records: 2.5 MB, against 36 MB without it (`AMessagePassedOn_IsNotReadIntoValues`, bound 18 MB).
- **A dict or list as one header, parameter, environment value or form field is its json (74).** A single value is as before.
- **An llm message is made in one place (75)**: `llm/type/message/this.cs` `From`, for every message. An image or bytes as content stop with `ContentNotText`, which names `Images`.
- `where` and `order` read their fields through the value door (69). `[IsNotNull]` asks the option as `Resolve` worked it out, so a setting's value counts (`Emission/Property/Data/this.cs`).

```csharp
var (judged, view) = await View.Send.Judge(data, context);
await format.Encode(stream, judged, context, view);
```

## Redirects (77) and the half-made message (78)

- plang follows every redirect of `request`, `download` and `upload` itself (`http/code/Default.cs` `Send`, `Hop`), with one client that follows none. `redirect.Next` and `redirect.Method` say what comes next, by .NET's rules; `RedirectTests` asks .NET's own client on the same server and compares what the server got (50 rows).
- `path.http.IsOrigin(address)`: scheme, host and port of the url the step named, asked at every hop; http to https on default ports is the same origin.
- To another origin: a header that holds a secret is left out and stays out (the content's headers too), and a body that holds one and would be sent again stops with `SecretRedirected`, which names only the origin. The method is decided first, so a POST answered with 303 is followed.
- A save to a url (`path/http/this.cs`) has its own client, which keeps a POST's body on 301 and 302 too: those stop as well.
- `View.HoldsSecret`: whether a secret the step named goes in what the view writes. The request's body channel passes it on.
- A request that held a secret, wherever in it, keeps the step's own url in `!Url`.
- A save that held a secret and is redirected (79): whoever is asked for permission sees the whole new address; the error on a no, and one of the network there, name only its origin.
- The http module's client has no time limit of its own (79): the step's `Timeout` is the only one. .NET's 100 seconds cut plang's own llm calls, which ask for two minutes.
- `terminal.start(Parameter=%password%)` is sent (80): the arguments are judged as the step wrote them and only then made a list. A list holding a secret is refused naming the variable.
- Every llm message goes through `message.From` (80), one already made too, and a message is copied whole. `list.query`'s parts are read by the query type's own `From`.
- Which headers go with the content is .NET's answer (81), so `Expires`, `Allow`, `Last-Modified`, `Content-MD5` and `Content-Location` are sent when there is a content, and a secret one is left out of a redirect to another origin.
- A redirect to an address that isn't http isn't followed (81): the server's response is the answer.
- An option is read once in a step (84, 85): `View.Option` answers a program's `Parameter`, `Environment` and `Keep` and a request's `Header` and `DefaultHeaders`. An empty one is as one left out; one that can't be read stops the step. A computed value's copy is worked out once. A text that is no dict is declined with its reason.
- `header "Authorization: Bearer %password%"` builds as `{Authorization: "Bearer %password%"}` (86): a dict holds a quoted text that is an entry's name, `:` or `=`, and what that entry's value holds. A value that is no dict is declined with `TypeConversionFailed` naming its type, a secret as any other.
- A dict where a list is taken is a list of one (88), so `Parameter=%form%` sends its json. The screen's answer to its host goes through `parent.Json`, the one place that picks the view for the link.
- A write through a path on a name of plang's own (`%!http.request.setting.defaultheaders%`) is judged as a send is (91, 94), in `variable/code/this.cs`, where the value is still as the step wrote it: a named secret is taken, one inside `%form%` stops. `%!data%` is the program's own and isn't judged.
- A record's member that can't be made from what a dict holds is declined naming the member and the kind of value, for every record (93): `kind/reflection/this.cs`.
- Not in the branch: a secret in a `.plang` file. It comes with the file format (97), so a plang file that is read is its bytes until then, and `kind.Check` stays. The tests written for it are `plang-file-tests.patch.txt` (`git apply` puts them back), for that branch to start from: 14, of which 3 should pass today (a copy by path, a read `as text` and `as binary`) and 11 are red for what isn't built.
- Plain bytes saved to a file land as they are, read or not, whatever the file is called (98): `channel/type/file/this.cs` asks for `Plain` after the value is settled and opened, so also for one a variable holds. An unread value (`source.cs`) and a file or url (`content/this.cs`) answer `Plain` when their type or format is binary. Before, they were written as the words `[12 bytes]`, or as base64 in json. Unread json is still saved as it came. The surface golden has two new lines, both overrides of `Plain`.
- A dict or a list given to a record's member that is a text is declined as a secret is (99): `Lowered` also takes the MissingMethodException C# answers there. It asks the slot as stored for its kind, since a read with no context has no other.
- A value that can't be read, written to a setting, is the write's error, and the setting stays as it was (99, 101): `Judged` in `variable/code/this.cs` reads it, once, for every write on a name of plang's own. With a type (`= %got% as bool`) `variable/set.cs` has read it already, and answers the failure itself, for a program's own variable too (103). Before, a module's option took it and the next request stopped instead. Not covered: a setting held in a program's variable (`set %s% = %!http.request.setting%`, `set %s.defaultheaders% = %got%`), which doesn't pass there and still gives a NullReferenceException.
- An error about a url shows the secret in it as `****`, now with a test for each of the two lines that do it (104): `http/IAddressed.cs` and `http/code/Default.cs`. In `View.cs`, `Option` keeps both its checks: the first is for a failure a variable holds, the second for a value that fails when it is read, and each has its test. The member that says why a secret in an entry stops a send is `Inside`; `Entry` is only the write of a list's or dict's entry.
- A save to a url reads the value first, so unread json is written again (`1.50` goes as `1.5`), not sent as it came (101). In the file channel's order (open, then plain, then encode) a `.plang` file nobody has read would be sent with the secret in it, and one that came twice too: `SavedToAUrlTests` pins both.
- Not in the branch: a faster read of a received dict, measured at 20,000 records as 503 → 411 MB and about 2.3 → 1.7 s. The diff is `received-dict-read.patch.txt`, for the backlog's work on the memory of lists and dicts.
- An upload that reports its progress can be sent again (`http/code/content.cs` reads its content from the start).
- An llm message whose content isn't text yet (made only when the generated check opens a literal `Message` slot before the run) refuses to be written (`ContentNotText`).

## What is next

The auditor, then the merge.
