# Stage 5: where a type is written for keeping, and where one is made again

For 122 (1), with an answer to 122 (2) and (3). Nothing here is built.
"Run" means a throwaway test printed it. The rest is from reading the code.

## 1. Who writes in the store's view, or the snapshot's

| Where | What it writes | A program's value in it? |
|---|---|---|
| `store/sqlite/this.cs:339` | every row of plang's store | yes: the llm's cache (`OpenAi.cs:450`), a setting |
| `actor/setting/this.cs:268` | a setting, signed | yes |
| `goal/setup/this.cs:135` | a setup step's record | no |
| `module/permission/give.cs:67` | a path and its permission, signed | no |
| `this.Snapshot.cs:24`, `snapshot/this.cs`, `snapshot/this.Wire.cs` | the snapshot, also inside a `.plang` file, a message or a db row | yes: every variable |
| `goal/this.Item.cs`, `goal/step/action/formal/writer.cs:29` | a `.pr`, and formal | only what the step wrote |
| `goal/step/action/this.Fingerprint.cs` | the bytes a cached step is known by | yes, hashed and never read back |

The fingerprint will hold a value's schema address from now on. Two equal values of two schemas are then two entries in the
cache. That is right, since their types differ.

A `.plang` file, a message and http write in `Out`. Nothing about a schema is in them, except inside a snapshot they carry.

## 2. Who makes a type again in those views

| Where | Can somebody else have written it? |
|---|---|
| `store/sqlite/this.cs:180`, every row | Not in the usual sense: plang wrote the row. Whoever can write the app's database file can write anything in it, as today. What arrived from outside is in there as a **value**, see 3 |
| `snapshot/serializer/Reader.cs` | **Yes.** It reads in the snapshot's view whatever the bytes came from: any text a program makes a snapshot, one in a request too. `resume` refuses one this app didn't sign, but `%snap.app…%` only navigates and asks for no signature (run: an unsigned one opens) |
| `goal/this.Item.cs:62`, a `.pr` | It reads in the store's view and calls the bytes the build's own (`built: true`), wherever the file came from |
| `formal/reader.cs:420` | It reads what the llm answered at build, in the store's view |
| `kind/reflection/this.cs:177` | `app.pr` onto the app. No program's value in it |

So the view alone doesn't say who wrote it. Two rules follow:

- **A `.pr` and formal never give an address.** Their source is the build's (`Source.IsBuilt`), and a step names a file by its
  name (18). Only a read with no such source takes the text form.
- **A snapshot nobody checked.** Navigated and not resumed, it could name a file to open: only one ending in `.schema.json`,
  only when a field is missing, and only with the program's own permission. What it could learn is little. Still, I'd rather it
  opened nothing. The snapshot's reader is where that is known, so the answer is there and not in the type's reader. **I have no
  shape for it yet that needs no new flag carried along.** See the questions.

## 3. Found on the way: a sender's data can pass for plang's own form (exists today)

A value written in the snapshot's view with nothing to add to its token is written bare. A dict is, so a dict that itself has
the names `type` and `value` looks exactly like the row of a typed value. All four were run:

| A request's body, held in `%form%` | on arrival | after a snapshot is read back |
|---|---|---|
| `{"type": {"name": "number"}, "value": "42"}` | a dict | **the number 42** |
| `{"type": {"name": "dict", "schema": "/createUser.schema.json"}, "value": {…}}` | a dict | **the snapshot can't be read at all** (`UntypedValueException`) |
| `{"a": {"type": {"name": "number"}, "value": "42"}}` | `a` is a number already | the same |
| `{"a": {"type": {"name": "dict", "schema": …}, "value": {…}}}` | **the body can't be read** | |

- The first two matter most. With stage 5 as it stands, the second would come back as a **createUser that nobody checked**, by
  the sender's word alone. That is what decision 8 forbids. And today a sender can stop a run from ever being resumed.
- The fix for those two is in one private body: the snapshot's `Record` in `View.cs` keeps the row around a dict that has both
  names. The store always writes the row, so it has no such problem (run: what was sent comes back as it was).
- The last two are the json reader's rule for any container (`IsTypedEntry`, called "the accepted rare collision" there). It
  reads outside json as plang's own rows. That is a decision about the core, and not stage 5's.

## 4. What is written today (run)

- The store writes each value and each entry as a row with its type. The snapshot writes a plain dict or text bare.
- A list writes its type once, as `{"name": "list", "kind": "dict"}`, and **each row its own `{"name": "dict"}`** in the store.
  So with nothing done, an address would be in each of the 10,000 rows.
- **For 122 (4):** a row whose type is the one its list says writes its type as today, with no address, and the list's `kind`
  has it. The same for a dict of one type. A row that is something else (a `bank` in a list of payments) writes its own. Read
  back, a row takes its list's type. A row taken out has that type itself, so kept alone it writes its address.
- A value two parts apply to has the address of the field in the file. Its `address` is written `#/properties/address`, whose
  type knows what the parts say since 115 (2). A field only a `then` names is at `#/then/properties/x`.

## 5. For 122 (2): an address never answers what it doesn't know

**The file is open before such a member is asked, and an address that is asked anyway throws.** Not two things, because
`type.Schema` is one member of a locked class, and a second kind of schema needs a second member there.

- `schema.Open(context)` answers the real type. It changes nothing: the app's list of schemas keeps the file, as now.
- An address knows its path, its place and its name, and answers `Is(word)` and `Is(path)` with a yes when they are its own. A
  no needs the file, since it may build on that one.
- `Property`, `Rule`, `All`, `Nullable` and all that is worked out from them throw on an address, as a plain C# exception: it
  means plang itself is broken. Nothing is answered wrongly in silence.

| Who asks | Today | With an address |
|---|---|---|
| `dict.Get`, `dict.Field`, `null.Get`, on a miss | `Schema.Unsent` | they are async: open, then ask |
| `Hop.Put` | `Takes`, not async | `Takes` answers no for an address, which means "ask" |
| `Hop.Check`, `list.Set`, the `make` they use | `Takes`, `Field` | async: open, give the value its real type, then as today |
| `item.Is(name)` | `Schema.Is` | async: opens for a no |
| `dict.Set`, `list.Add`, not async | `Field`, `Of`, `IsSilent`, `Takes` | the doors above open first. One reached another way loses the type, as every change nobody checked does |
| `type.Is(type)`, not async | `Schema.Is(schema)` | yes for the same file and place; any other pair needs the file |

The callers of `type.Is(type)` (by reading): it only looks at a schema when the type asked **for** has one. That happens in
four places: `dict.Set`, `list.Set` and `list.Add`, which stand behind a write that has opened the file, and a default in
`make`, whose types come from an open file. `variable.set` turns such a type away before it asks, and the word `is` goes by
name, through `item.Is(name)`, which can wait. So nothing that can't wait needs an unopened file.

## 6. For 122 (3): one file and one place are one type

Two types are the same when their files and places are the same, kept or not. The short form has neither, so there it is the
fields: two are the same when the fields are.

This changes one thing. Today a value made before a file changed and one made after are of two types, since the file was read
twice. By file and place they are one. An address can't tell which reading it was, so it has to be so for a kept value.

## Questions

1. Point 3's first two: may I fix them now, in a commit of their own before stage 5? It is `View`, a private body, no new member.
2. Point 3's last two: leave them, or take them to Ingi as their own matter?
3. A snapshot that is only navigated: is the program's own permission enough, or must it open nothing?
4. Point 6: is it right that a file's change no longer makes two types?
