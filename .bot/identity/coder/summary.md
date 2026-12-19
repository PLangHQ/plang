# identity — coder summary

**Version:** v10. Decisions 107, 109 and 110: the command line sets the app by its own paths. One generic rule, no per-mode code.

## What this is
Before, the command line read its flags into a list of settings and modes and kept per-mode code: `Mode`, `IMode`, `goalFile` and a seeded `%path%`. Now each `--path=value` is written on the app through the same door a `set` step uses (`%!app.<path>%`):
- `--x` alone names an object, so it means `--x.enabled=true`.
- `--x` alone on a bool means `--x=true`.
The member's type decides which.

`app.debug`, `app.build` and `app.test` are null on a plain run. The first write on one makes it, through the write-in door. A made one is on (`enabled` true) until `--x.enabled=false`.

`app.Mode` is the one answer:
- Build when `build?.enabled`;
- Test when `test?.enabled` or the app's maker is testing;
- else Run.

`app.Start(goal)`:
- building, it runs the build;
- testing, it runs `/system/test.goal`, handed the goal named as `%path%`;
- else it runs the goal named, or Start.

Module settings live at `app.module.<name>.setting`. On the command line they are `--module.<name>.setting…`. `%!llm.setting%` still reads them, because the root falls back to the module. Debug and build keep `--debug.setting…` and `--build.setting…`; their rows are kept under `app.module.debug.setting` and `app.module.build.setting`.

## What was done
- `PLang/app/module/start.cs`: `Apply` writes each line path through the parser and `variable.Set`. A bool on an object member goes to `.enabled`. A refused write is `ArgumentRefused`, naming what the line said, with the path's error as its cause. `Values` and `Mode` are gone.
- `PLang/app/this.cs`:
  - `test` and `build` are null until written.
  - `Mode` reads `enabled`.
  - `Start(text? goal)` routes as above.
  - The goalFile lookup is gone.
  - New: `app.channel(context)` is the asker's actor's channels.
- `PLang/app/test/node/this.cs` (new): the testing node, with `enabled`.
- `PLang/app/module/build/this.cs` and `PLang/app/module/debug/this.cs`: each is an item with `enabled`.
- `PLang/app/type/item/this.cs`: a whole-setting write (`--test.setting={…}`) goes through `setting.Set(value)`, and the owner answers itself.
- `PLang/app/type/item/setting/this.cs`:
  - A dict is written option by option.
  - An option that holds members (debug's `length`) is kept one leaf per address. A dict option (an environment) stays a value.
  - `Paths` includes a module's `<module>.setting`.
- `PLang/app/type/item/setting/module/this.cs`: the setting's path is `app.module.<name>.setting`. The `NoOption` key became `UnknownSetting`.
- `PLang/app/actor/context/this.cs`: an actor's own context reads and writes the actor's settings, so what the line writes as the system every actor reads.
- `PLang/app/goal/step/this.Scope.cs`: the step's settings are found through `Setting.Find`, the one lookup.
- `PLang/app/module/this.cs`: a module makes its read-through closure only when it is a layer. Root birth is −13,158 B (probe: 2,226,103 B before, 2,212,945 B after). A plain birth no longer makes the test node (120 B).
- `IMode` and `actor.setting.Mode` are deleted. `app.debug` presence checks read `enabled`.
- `os/system/test.goal`: the default `%path%` is now `'/'`, the app root. A goal's `'.'` resolves against `/system/`.
- Re-pinned under 109/110: the surface golden, `WritableTests`, the PickList decider fixtures.
- Tests: the store, line and Flag addresses moved. The routing tests read `Mode` and `Line.Goal`. `.Testing()` goes through `app.Test()`.

## Decision 111 and codeanalyzer v27's findings (second commit)
- **111:** the line refuses a `--path` nothing on the app answers (`UnknownSetting`: `--debgu`, `--callstack=…`, `--nothing.here`). `start.Names(path)` reads the path step by step: a name that holds nothing, that its owner doesn't list, on a property owner, is refused. Past a name a write makes, the write's own door answers (`--debug.setting.gaol` is the setting's refusal). The set door is unchanged; a `set` step still adds properties.
- **1:** with both `path=` and a goal word, the goal word wins. With no goal word, Launch hands the runner the `path=` the line gave, resolved from the app root. Before this, `plang --test path=module/list` failed: the plain text resolved against `/system/`.
- **2:** `item.Set` asks the member's type (a setting class), or for a key the type doesn't list, the owner's read. There is no "setting" literal.
- **3:** terminal `program.IsPlang` writes the child line's `channel.setting` paths through the set door into a child context that is let go. `setting.Apply(path, …)` went with it (surface −1 line).
- **4:** a whole-setting dict is all or none: tried first in a child context, then written.
- **5:** `Mode`'s doc says which question each asker means. **6:** `Holds` became `Names`, and it returns the path's member type or the refusal.
- The MissingDeciderKey hint and the decider docs name `%!app.module.llm.decider.setting.key%`. A write through `%!llm…%` lands at `app.module.<name>.setting` (pinned).

## codeanalyzer v28 (third commit)
- `start.Names` answers a `data`: the member's type, or the refusal.
- `setting` is a listed member of every owner that has settings. The type list's `Code.Setting` fact names the class: `ISetting<T>`'s T, else `setting` for an owner that answers its own (a module, an action). `item.Settings(context)` reads it. `item.Set` asks the listed member's type, with no read per unlisted write. The test node names `ISetting<test.setting>`; `IConcept`, its fact and the node's `"setting"` branch are gone.
- What moved: the surface golden (`.setting` on 11 types, `IConcept<T>` removed), and the size and duration page goldens in `Documentation/v0.2/type-reference-generation.md` (a `## setting` member).
- Launch hands what's tested whole: a path as it is, a text resolved once from the root context.

## codeanalyzer v29 note + `.setting` teaching
- `Code.Setting` has one source: the `ISetting<T>` a class names (the most derived T when a subclass names its own beside its base's). The reflection on a `Setting(data)` override is gone. module names `ISetting<setting.module>`, action `ISetting<setting.action>`, clr and type (so kind) `ISetting<setting>`.
- `actor.setting.Get(host)` takes the named T kept at an address of its own, so a base `setting` named by a dynamic owner never reaches `Address`.
- Teaching: `os/system/type/{size,duration}/setting.notes.md` (what `standard` holds). The size and duration page goldens gain the line; the decider fixtures and module pages did not move.

## Decision 113 (replaces 112): what's tested is said to `app.test.list`
- `app.test.list` takes what's tested: paths, one or a list, text or path. `test.list.Set(value, context)` makes each a path from the app's root as it is written; nothing is found then. `test.list.Find()` finds the tests once, the first time it is asked (`LazyInitializer`): a file is that test, a folder every test under it, in the order named; given nothing, the whole app. It goes through the same `Discover` body that the `test.discover` action uses.
- The test node routes a write on `list` to `list.Set`, and a read of `list` asks `list.Find()` first (`PLang/app/test/node/this.cs`). There is no `app.test.path`.
- On the line: `--test.list=x`, `--test.list=[…]`, `--test={"list":[…]}`. The dict form becomes `--test.list` because `start.Write` writes a dict given to an object member as its members. A goal word under `--test` is refused (ArgumentRefused, naming `--test.list=<word>`). `start.Names` no longer reads the last name of a path, so a write's check never triggers a find.
- `test.list.Start(given)` adds tests only when given is another list (a goal's own discovery); running its own found tests adds none twice. `Run` no longer adds.
- test.goal: `- test.start tests %!app.test.list%`, then `- test.report` (its .pr waits on the builder bot).
- `test.discover` is back to one `path`.
- Kept from 112: Launch no longer reads `%path%` (a user's `path=x` is only a variable); property.Write makes a typed list member through its type's `Make`; the v30 note (`actor.setting.Get` asks the one fact, then the class→address dictionary).

## codeanalyzer v31 (113 review)
- A path that can't be listed: `Find` answers NotFound naming it (the listing's own answer). `test.start` with no tests given starts the app's own list and asks `Find()` itself, so the refusal is its answer; test.goal is `- test.start the app's tests` (its .pr waits on the builder bot). Passing `%!app.test.list%` as a parameter lost the error: a failed `!` read reaches the slot as a success holding nothing (core variable plumbing, reported, not changed).
- The line refuses any property written twice, in any case: "'--test.list' is written twice: write it once" (`module/line/this.cs`). `name=a name=b` is now refused too.
- `Discover` takes pattern and subfolder nullable; the defaults live in it alone.
- `_given` and the find agree under one lock in `test.list`.
- `--test.lst=x` refuses in 111's words: `start.Unknown` is shared by `Names` and by a write that finds no place at its last name.
- property.Write's `Make` change is dropped: no production door reaches a plain `list<T>` member.
- PrLoadTests: test.goal has 2 steps.

## The cause behind v31 #1: a slot's read that answered an error
- A slot holding one variable (`%!app.test.list%`) opened the variable's read and checked only that it was initialized. A read that answered an error is initialized but holds nothing, so the slot became a success holding nothing, and `Use` said "has no value".
- The three full-match reads now land the read's own error on the data that asked (`data.Fail`): `type/item/source.cs` (a typed slot, as a .pr holds it), `type/item/variable/this.cs` and `type/item/text/this.cs`. An unset variable is unchanged.
- Pinned at the door production uses: the step from /system/test.goal's `.pr` (`Code[0]["tests"].Data`) hands test.start NotFound. Each of the three hunks was mutation-checked.
- Workaround undone: test.start's Tests is required again, test.goal is `test.start tests %!app.test.list%` (its .pr already matches), and the surface golden is back to `4d3ba7d85`.
- `--test.lst` names the plang path: "'lst' is no member of app.test".

## Stage 6 — a value says who signed it (v11, decisions 34/36/44/66/83)
- `signature.@this.Identity` is the `module.identity.Identity`, tagged `[LlmBuilder]`. Just signed, it is the identity the signer was handed, whole. Read off the wire (`data/schema/signature.cs`), it is `Identity.Create(text)`, a key with no private key.
- `Write` writes the signer by `Identity.Key(w.Context)` (its public key); `ToSigningBytes` signs `Identity.PublicKey`; Ed25519 verify reads `Identity.PublicKey` at NSec.
- The signer's readers (`snapshot/resume.cs`, both `IsOwn`) use `signature.Identity` directly.
- Found: the member was never `[LlmBuilder]`, so `%x!signature.identity%` always answered NotFound. The old "IsItsName" test passed on the text "null"; it now asserts the key.
- Pins are in `VerifyActionTests`: the signer is the Identity; out/store/debug write the key and never the secret; a read-back verifies and equals the signer; `is` a text key. Writing the identity whole was mutation-checked red.

## Open / next
- With Ingi (v31 #4): the test node's `"list"` literal in Get/Set.
- The architect's backlog: reading back an option of a module with no setting class (`%!http.setting.timeout%`) answers null. It is older than this branch.
- `doc/settings.md` still shows `--llm.setting.cache`, and its examples need re-running.

## Code example
```csharp
// start.cs Apply: the line asks what the path names, then writes through the set door
var (unknown, type) = await Names(path);
if (unknown is not null) return system.Error(unknown);
if (value.Peek() is bool.@this && type is not null && !typeof(bool.@this).IsAssignableFrom(type.ClrType))
    path += ".enabled";
var parser = new parser.@this($"%!{path}%", app.type.list);
if (parser.Whole is not { } variable) return system.Error(parser.Error[0]);
var set = await variable.Set(value, system);
```
