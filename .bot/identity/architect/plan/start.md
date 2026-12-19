# identity

Traces to: the identity talk with Ingi, 2026-11-21 to 12-17, and decisions 1–128 in `.bot/identity/architect/summary.md`. Ingi: "já, í texta lýtur hún fyrir að vera tilbúin. Svo þú mátt skrifa þetta upp." This file says only what holds; the replaced decisions are the table at the top of the log.

## Why

Two things in runtime2 don't hold up once a run can come from outside.

- **Who is asking is guessed.** `%Identity%` falls back to the app's own identity when the User has none (`type/item/variable/list/system.cs:24-25`). So an unsigned caller passes `if %Identity% is %MyIdentity%`. And the two variables are different kinds: `%MyIdentity%` is an object, `%Identity%` is text. Identity also has no comparison of its own, so `%MyIdentity% == %MyIdentity%` is false today.
- **Access is a question to whoever runs the code.** The gate asks the acting actor "y/n/a" and keeps the grant per actor, System or User (`path/this.Authorize.cs:46`, `actor/permission/this.cs`). That cannot carry a request from a web caller: the caller does not own the machine's disk. It also makes the console User and the web User differ at `.data`, which Ingi called inconsistent on 11-21.

The design answers both with one idea: **each app answers for itself, in a tree of apps**. Every app has its own key. Whoever holds a path signs access to it. The machine's root app holds whatever no app holds. Ingi's longer aim behind this, plangOS (a daemon that starts apps), is the reason the root is an app and not a setting; *anything deeper is Ingi's to add.*

## The design

**Keys.** An app's key is the one in the `.data/system.sqlite` of the folder it sits on (25; default settings, and a provider may keep keys anywhere, 1, 21). A sub app in its own folder has its own key. A sub app on its parent's folder opens the parent's `.data`, so it already has the parent's key, and nothing changes for it (49). The root app's key comes from settings, kept by default in the user's OS app data folder (`%LocalAppData%\plang`, `~/.local/share/plang`, `~/Library/Application Support/plang`; 21).

**Identity.** The Identity owns its private key, and only the System's has one (40). Only the System signs (24): the signer is handed the System's identity and signs with it, never looking up where keys are kept (40). The key is the Identity's own `[Store, Sensitive]` member, saved with it in the identity row; making an identity is one save (83). A step can hold the System's identity and still never reach its key: plang reaches only `[LlmBuilder]` members, and every view a step writes through masks `[Sensitive]` (44). What finds an identity is its public key, and a signature points at its signer by that key, never writing the identity whole, so no signature, snapshot or wire carries a private key (83).

An actor's identity is asked, `actor.Identity(context)`, and its role answers it: the System's asks the identity code; a User's is none, never the app's (46), until a request sets its signer (90). "Who is this app?" has one answer, the identity code's `Default`, read from the app's own identity rows. A read of `%MyIdentity%` is answered at the read, by the memory's read door, as the identity itself, a new Data each read: nothing holds a stand-in, so a copy, a set or a signature holds the identity, a failed read is that read's own, and a new selection is seen by the next read (89). The signer asks the System's identity, once (87, 89).

| the run came through | `%Identity%` |
|---|---|
| a local start (console, window app, a local schedule) | none: signing is always the System's, and nothing asks who is at the console (90) |
| a request | whoever signed it, else empty (8) |

`%Identity%` is the asker's actor's identity, `%MyIdentity%` the System's (39, 89); the sync system variables (`%Now%`, `%GUID%`, …) are each their own class (48). An Identity compares itself by its public key, exactly, with another identity or a text read as a key (5, 35–37); it ranks above text (120 against text's 100, `text/this.cs:466`), so with text on either side of `is` the Identity's compare drives, never text's case-blind one (36). The app's identities are a list of their own type, held by the identity setting, the one the app signs as first, its archived ones its own `Archived` (47, 68). A settings row is the app's when one of them signed it, in use or archived; a snapshot resumes only when one in use signed it (67). Who signed a value is `%x!signature.identity%`, the signer's Identity, verified first; there is no other door (34, 66).

**Access.** Access follows the app, never the actor (19).
- In its own folder an app needs no access, whatever the actor (9). It reads and runs what ships with plang, the os folder (32).
- `.data` is plang's stores'. The app reaches it through them, whatever the actor; a step's file verbs treat it as outside the app, so a read is asked through `PermissionDenied` (71). The stores open their files there through a kind of path only they hold. A direct GET of `/.data/…` is also the webserver's dot-folder rule (20).
- Anywhere else, the gate asks the access module (`access.check`, through the composed door) and returns its answer whole: ok, or `PermissionDenied` carrying the path and the verb (10, 55). The runtime asks nobody.
- An access is the access module's type: the identity it is for, the path, the verbs, whether it is for the session only. Its kind is decided at its birth: a path with a wildcard is a glob, any other exact (58, 59). Its signature says who gave it and until when (11). An app's accesses are a list of their own type, held by the access setting, and the list answers the check (57).
- An access is bound to the app it was given to (17) and counts only when the app the path is in signed it. Each app answers "is this path in my folder?" for itself, the nearest first, up to the root, which answers for whatever no app holds (16, 18; `App(path)`). The root holds such paths by definition, not by its folder: a path on another drive (`D:\` when the root is at `C:\`) and a URL are the root's. So an outside http GET is asked through the root's handler, as today it is asked at the gate (`path/http/this.cs:116-119`).

**`PermissionDenied`.** The runtime ships an app-wide error event, `os/system/event/PermissionDenied.goal` (22, 62, 65, 114):

```
- on error key 'PermissionDenied' in any action, request access to %!error.path%, %!error.verb%, then retry
```

`request access` is a door to the access provider's `Request` (61). The provider finds the app the path is in and runs that app's `/system/access/HandlePermissionDenied` as that app's own System, so what it gives is signed with that app's key (60). The handler asks the person (Ingi's sketch as plang, 64) and returns the signed access, or throws `PermissionDenied`. The access joins the asking app's accesses, and the failed action runs again by itself: the user's step names no retry (62). An error with any other key passes by untouched.

An app replaces either file with its own: `system/event/PermissionDenied.goal` changes what it does when it is refused, `system/access/HandlePermissionDenied.goal` how it answers for its own folder (65). A missing handler is a 404, which the retry's `PermissionDenied` carries in its list (60). Whether a user can change the root's handler, the one asked for paths outside every app, is parked in the backlog.

**Start.** The runtime always starts the root app first, in C#, at the OS root (14, 31). The root starts the requested app as a sub app through the app's own action, `app.start`, the door a plangOS daemon would use too (52). `os/Start.goal` starts plangOS and is not part of this. Every app has one birth method, its folder (a file path, passed on whole) and its origin; a root's stores are where its maker says (50, 53). A sub app's actors take their parent actor's channels, so the app started under the CLI's root owns the terminal (51).

## Stages

The expected code for each stage is in `expected.md`. That file is Ingi's, never the coder's. **The order is 1, 2, 8, 7, 3, 6, 4, 9, 5, 10**: 1 and 2 stand alone, 8 follows them (92), 3 needs 7 (every app the CLI starts becomes a sub app, 70), 4 needs 3 (the tree needs a root) and 6 (it compares by the signature's Identity), 9 reshapes 4's access, 5 needs 9, and 10 comes last.

1. **The Identity answers for itself.** Identity compares itself by public key (`Order`); `Made` goes. The app's identities are a list of their own type, its archived ones inside it; `IsDefault`, `IsArchived`, `Public()` go, and the identity code answers `List` and `Default`. Each sync system variable is its own class; `%MyIdentity%` and `%Identity%` are answered at the read by the memory's read door (`Get`, NEW `_system.Ask`), as the identity itself, a new Data each read (89). The actor's identity is asked, `Identity(context)`, its role answering: the System's asks the identity code, a User's is none (46, 90). The first identity is the default (78). The signer works out who signs, once: the `sign` action's `Identity`, empty the System's (87, 89). Identity ranks above text (36). A local start sets no identity on the User: `Executor.cs:46` and `test/list/this.cs:187` go (90).
   No old shape is read (no backward compat; plang 0.2 is unreleased, so only developers' stores are old): a `.data` written before this branch is deleted. Nothing old is trusted again: every old signed row fails verify, since the signed bytes changed (66, 83).
2. **Each app's key is in its folder's store.** One answer, the identity code's `Default`, from the `.data` of the folder the app sits on. `origin.Identity` goes, and the handoff `System.Identity = identity` with it.
3. **The root app and `app.start`.** `app` has one birth method; a root's stores are where its maker says. The disk takes its folders as paths and asks each where the OS lands for it. `Executor` makes the root at the OS root, with its stores in the user's app data folder, and runs `app.start` through the composed door; the command line's settings and variables are its parameters, the requested app's. The Executor keeps reading the line (`start.Parse`) and making the root; everything else `Configure` does (`Executor.cs:61-159`) lands on the requested app through `app.start`: writing the line's settings and checking its mode words, debug's step timing, opening the test list, the user's variables, `Debug` and its `Activate`, `Build` and its cache skip into llm's setting, the test or build `path`, and the goal to run. Configure's tests then observe the requested app. A sub app's channels are a layer over its parent's. Tests make apps through `Parent.App(folder)` and one own-root helper; that move is the stage's first commit, mechanical, before any behaviour changes (1,710 `new app(...)` in 694 test files, plus `Executor.cs:42`, `snapshot/this.Resume.cs:20`, `test/list/this.cs:185`).
4. **Access by the app tree.** `App(path)` on the app and its origin. The access type with its exact and glob kinds, the access list, the provider's `Check`, `access.check` and `give access`. The gate: in the app's folder or reading and running the os folder, yes; else `access.check`'s answer. `.data` is plang's stores': a step's file verbs treat it as outside the app, and the stores open their files there through a kind of path only they hold (71). The gate's answer stays `PermissionDenied` (114). Each access is its own row in the app's store, keyed by verb and path, the giver's signed access as the giver sent it, signed by nobody else; the check goes access by access, each one's signature verified before its giver is trusted (118, 119). Its path is a path in the asking app's view, written and read as is (122–124). Stage 9 reshapes the access as a path's permission. A signed list stays signed whole, its rows plain values. The per-actor grants, the roles' standing grants and the y/n/a question go.
5. **`/system` handles `PermissionDenied`.** `on.event` takes an `on.error` clause as its action; the held action answers which event runs it (63). `PermissionDenied.goal`, `HandlePermissionDenied.goal`, `request access` and the provider's `Request`. The access's path is the place the asker's gate refused, handed whole to the giver, who signs it unchanged; `Keep` runs in the asker's context, since the key is the asker's form (124). Who may run `give` is decided here (codeanalyzer v36 finding 2).
6. **A value says who signed it.** The signature holds the Identity object, and writes it by what finds it, its public key, as the snapshot view writes a value something finds (`View.cs:226-230`); the signed bytes cover that form, and it reads back as a text read as a key (36). So a signature never writes its signer's private key, in any view (83).
7. **A sub app owns the kinds and actions it adds** (70; the backlog's "Sub apps own their code", part (a)). A kind a sub app adds to a type it shares, and an action it adds to a module it shares, go into its own layer of that element (74): the first kind it adds to `text` makes its own `text` over the shared one, its kinds its own and a miss read through to the one under; the first action it adds to `file` does the same for the module. Its list and registry find their own layer first, and the shared type and module are never written. A value made in the sub app holds its layer, so "the same type" treats a layer as the type it lies over (a type is equal by name, kind and strictness already). The root follows the same rule, so the origin no longer answers `Hold` or `Register` (75). An app that adds nothing makes no layer; one that loads a DLL holds code of its own and reads its own goals; the next sub app made from the same parent sees only what the parent added (76). The DLL unloading with its app stays in the backlog.
9. **A path owns its permission** (126). The `access` type, its `exact`/`glob` kinds and `access.list` go. `permission` is one type, `{identity, verbs}`, one name in C#, plang and the saved form. A given permission is a `permission` property on the path's Data, beside its signature, signed with it by the giver; the path's value stays its text, its kind in the Data's type. `%x!permission%` is what the Data carries, as `%x!signature%` is. The gate stays the path's `Authorize`: its kind's rules (own folder, os folder, stores), else the app's kept permissions (rows keyed `<verb>!<path>`), each counted only when its own signature verifies and its signer is the app the place is in. A permission another app sends is about its own places and never counts on ours. Who may give a permission is decided first (codeanalyzer v36 finding 2).
10. **The reader as the writer's mirror** (128, with 116). `ReadContext` goes. A reader is made per read, as a writer is per write, and carries its `View`, its asker (`Context`) and the `Source` it reads (`IReader`, as `IWriter` carries `View` and `Context`); `ITypeReader.Read(ref reader, kind)` takes no bag. What the bag copied out of the source is asked of it: its type's `Template`, its variables, where it came from and whether it is the build's own (`Origin` and `IsBuilt` were one fact twice). 116: the read stops deciding trust: `Verify`, `DeferVerify` and `Window` go, every truster verifies (as `snapshot/resume.cs:49-59` does), and a value is handed on, never copied. The parameters nothing passes go (`Wire`'s `template`/`verify`, `Decode`'s `template`/`origin`). The two traces: `reviews/readcontext-trace-architect.md`, codeanalyzer v40 `trace.md`.
8. **A failure isn't kept, and one door for a value** (88, 95, 91, 92, 102). 88 first: `data.Value()` keeps an answer only on a success, so a variable whose read fails keeps its value (a file reference stays unread) and the next use reads again; the error is on its Data until a read succeeds, which clears it (`Carry`, internal). A template reads "not there" from the 404, never from a null answer (95). Then 91: `data.Value()` is the only way to get a value: `Open()` goes, and a use that needs an unread json parsed gets it from `Value()` (its 10 calls in 6 files). No new door on `data`. `Value()` means "I need the content": it reads and parses (a json source parses through its kind and the Data keeps the parsed value). A write never asks `Value()`: it hands the value it holds to write itself, so a value not yet read writes its bytes as they are, and a parsed json writes through its kind (102).

Changes to the locked core, each Ingi's yes: `App(path)` (4); one birth method for `app` (3, 50); a channel list born over its parent's (3, 51); the registry finds an action directly in `app.module` as module `app` (3, 52); the door takes a file path and `file.Combine` declares the file it returns (3, 53); `on.event` takes an `on.error` clause (5, 62); a NEW internal kind of path, the stores' (4, 71); `Verb` moves to path as the plang type `path.verb`, a choice (4, 72, 117); a type born over another and a module born over another, a sub app's own layer of each (7, 74); a wire that knows it holds text, `wire.text` (125, 127); `IReader` carries `View`, `Context` and `Source`, and `ITypeReader.Read` takes no `ReadContext` (10, 128).

What the decisions take out of or change in the locked core, each named by the decision Ingi said yes to: variable memory, where `%Identity%` becomes an Identity object and the system table a class per variable (1, 48); path's surface, where `Request`, `Keep` and the protected virtual `Question` with its http override go (4, 55, 57); the wire, where a signature's identity writes itself as an Identity and the signed bytes cover that form (6, 66); variable memory's read door, where `Get` answers `%MyIdentity%` and `%Identity%` at the read, awaited, and their two stored cells go (1, 89); the actor, whose identity is asked (`Identity(context)`, its role answering) instead of stored and copied (1, 89, 90). the type system's readers, where `ReadContext` goes (10, 128, 116). Nothing is added to `data` or `app`'s properties.

## Tests (each red without its stage)

The plang proof is `start.goal`: one goal per stage, each behaviour a comment with the step that runs its test. C# pins what plang can't reach (the door, the tree walk, the signature check). Ingi's wording is high level, and the coder rewrites each test in plang that builds, keeping what it proves.

## Demolition (verdicts are the contract; order inside a stage is the coder's)

**Stage 1**
- [ ] `variable/list/system.cs`: the fallback `(Identity ?? DefaultIdentity)?.PublicKey` (`:24-25`) → the actor's Identity object; the static `Table`, its rows, `Contains`, `Names` → a class per variable in `variable/list/system/` (48). Its callers in the variable list: `variable/list/this.cs:352` asks `this[name] is not null`, `:378` and `:406` read `All`.
- [ ] `identity/code/Default.cs`: `:31`, Get's "refresh cached %MyIdentity%", goes. A new default, set default and the default renamed drop nothing: every read of `%MyIdentity%` asks (89). On a fresh app the first identity created is the default, holding its key before its row is saved; no 'default' is made beside it (78).
- [ ] `actor/this.cs`: `DefaultIdentity` goes (39). `Identity { get; set; }` becomes asked, `Identity(context)`, its role answering (89); the local start's copy goes (`Executor.cs:46`, `test/list/this.cs:187`) and the tests that set a local User's identity change (90).
- [ ] `identity.cs`: `Made`, `IsDefault`, `IsArchived`, `Public()`; the identity reader's two flags (`serializer/Reader.cs:29-30`) (47).
- [ ] `IIdentity.cs`, `Default.cs`: `LoadAll`, `Current`, `GetOrCreateDefaultAsync` → `List`, `Default`; every `…Async` name loses `Async`; an `IContext action` that reads only `.Context` → `context` (45, 47).
- [ ] Both `IsOwn`s (`type/item/setting/this.cs:130-141`, `identity/setting/this.cs:21-28`) and resume (`snapshot/resume.cs:61-73`): each key-string compare → the identity list's `Contains`, the `IsOwn`s its `Archived` too (47, 67, 68).
- [ ] `ISigning.cs`, `Ed25519.cs`: `SignAsync(action)` → `Sign(action, identity)`, its identity lookup gone; `VerifyAsync` → `Verify`; the two primitives leave the interface (40).

**Stage 2**
- [ ] `origin.Identity`: from the origin interface, `origin/code.cs:67` and `actor/this.cs:234`.
- [ ] The handoff `System.Identity = identity` (`identity/code/Default.cs:341,345`): the identity row signs itself: a setting answers who signs its row (NEW internal virtual `Signer` beside `IsOwn`; the base the app's identity, the identity setting its own first identity), and the settings' `Save` signs every row with it, in the view the store writes, before `Store.Set`, so the wire skips it. The identity code changes its own copy, never the one `Get` serves: the two lists copied too, a rename making a renamed Identity. A failed save leaves memory as it was, and its error is the answer, whole (81, 82).
- [ ] The key row (83): `identity/key/setting` and its tests, the identity code's `Keep` and its key-row lookup, the Identity's loader `Key(context)`. The key is the Identity's `[Store, Sensitive]` member again, saved in the identity row; the Identity overrides the item's `Key(context)` to answer its public key, what finds it.
- [ ] The placeholder (81): Identity's `selected` constructor, `_selected`, `_load`, `Load`, `From`, `Take`, `Fact`; the four `System.Identity = null` lines in `Default.cs` (done at 9e9bfb3f2). The pointer that replaced it goes too (89, next item).
- [ ] The stand-in (89): `module/identity/type/self.cs`; the `myidentity` and `identity` DynamicData cells (`variable/list/system/`); 81's line in `computed.Value`; 86's two lines (`Ed25519.cs` open, `Self.Cacheable`); check 8's fix. `%MyIdentity%` and `%Identity%` are answered by the memory's `Get` at the read; the System's role asks the identity code.
- [ ] A sub app made by a User is no longer its caller (49): `PLang.Tests/Runtime/App/Identity/SubAppFullPassProbeTests.cs:136,153` and `…/FileSystem/PermissionTests/SameRootSubAppProbeTests.cs:128-129` are rewritten for it; the comment at `module/snapshot/resume.cs:63` ("a sub app's is who made it, stored nowhere of its own") goes.

**Stage 7**
- [ ] `origin/this.cs:61-67`: `Hold` and `Register` leave the origin, with `origin/code.cs:69-75` and `actor/this.cs:236-244` (the `TypesShared` and `ModuleShared` refusals for adding) (70, 75). **Stays:** `Remove`.
- [ ] `type/list/Registry.cs`: `Hold` (`:241-246`), `Holds` (`:250`) and the list's `_origin` (`type/list/this.cs:43`); each kind `Enlist` makes (`:301-350`) is born holding the list's own type of its name, a layer made on the first ask (74, 75).
- [ ] `module/this.cs`: the private `Register(module, action, type, asker)` (`:135-141`); `Of` (`:162-172`) answers the registry's own module, a layer over the one below made on the first ask; `Named` (`:121-122`) answers its own first (74).
- [ ] Tests that pin `TypesShared` or `ModuleShared` for adding are rewritten for the layer; the coder lists each.

**Stage 3**
- [ ] `app`'s public constructor and its `environment` (50).
- [ ] `filesystem.Land(string)` (`filesystem/this.cs:41-45`): the path answers its `Location` (54).
- [ ] The actor origin's `Console => true` (`actor/this.cs:198-200`) → false (51).
- [ ] The tests' direct `new app(...)` calls → `Parent.App(folder)` and the own-root helper (53), the stage's first commit.
- [ ] `Executor.cs` `Configure`: all but reading the line and making the root → `app.start` on the requested app (52).

**Stage 4**
- [ ] `actor/permission/this.cs`: `_standing`, `_once`, `Stand`, both `Find`, `Stands`, `Allowing`, `Add`, `Revoke`, `Saved`, `Save` and the `ISetting<setting>` side. **Stays:** `Ask`, the consent door for the identity module (`identity/code/Default.cs:245-253`) and build's "Create new app?" (`module/build/this.cs:62`), which are not access. It takes the question only and answers y or n; its `Grant request`, its `granted` callback and the "a" answer go, and so do `Consent`'s `verb` parameter and both callers' fake requests (73).
- [ ] `actor/permission/setting/this.cs`, the per-actor grant row → the app's access setting.
- [ ] `actor/role/this.cs:89-102` `Stand`, `role/system.cs:77-81`, `role/user.cs:115-116`. The roles keep `Name` and `In`.
- [ ] `type/item/permission/this.cs` → the access module's `access` type with its exact and glob kinds. `Actor` becomes the identity it is for; the `Match` choice and its switch (`:101`) go (58). `Verb` (`:21-27`) moves to `type/item/path/verb.cs`, the plang type `path.verb`, a choice like `path.subfolder` (72, 117).
- [ ] `path/this.Authorize.cs`: the `Ask` in `Authorize` (`:46-47`), `Keep`, `Request`, `Standing`'s stores refusal by role (`:71-73`) and `Permission.Find`, and `Question` with its http override (`path/http/this.cs:116-119`). **Stays:** `Location`/`Spot`/`Loop`, `named` + `AskedByOs` + `Anchors` (56; the backlog holds the open question), and `IsStore` (`:85`): the stores' folder is left out of the app's folder for a step's verbs, and the stores' own kind of path answers yes (71).
- [ ] `path/file/this.Operations.cs:448-556`: the bundled `Ask` (`:508`) and `Keep` per place (`:513`). The walk's per-entry check and `List`'s filter (`:148`) read the new gate. **Stays:** `:463-464`, the stores folder is never moved away; its refusal, which builds a `Request` today, becomes an error of its own naming the stores' folder, never `PermissionDenied`, since no access opens it and the event would ask for one.
- [ ] The gate's callers outside path read the new gate: `module/terminal/type/program/this.cs:110,116`, `module/terminal/code/Sandbox.cs:104`, `module/browser/type/browser/this.cs:78`, `module/screen/type/screen/display/this.cs:51`, `channel/type/file/this.cs:30`, `store/sqlite/this.cs:104` (the store's own kind of path, 71); `path/this.Operations.cs:50,60` gates every scheme, http included.
- [ ] `type/item/setting/this.cs:122-125`, `Refusal`'s text ("a grant is given when the actor is asked at the gate") → an access is given through `give access`.
- [ ] `error/PermissionDenied.cs`: **stays** as the gate's answer (114), carrying the path and the verb, and for `Ask`'s consent denials, carrying the question the actor said no to (73). Its grant goes.
- [ ] Tests: the grant, consent and standing pins go with their code: `AuthorizeTests/` (ConsentAsk, AskAnswer, GrantKeep, PersistedGrantCannotOverrideStores, StoresFolder*), `StorageTests/`, `RoleStandingProbe`, `StoreStandingProbe`, `Standing`, `OsFolderGrantTests`, `MoveCopyBundledConsentTests`, `FileSystemPermissionFlowTests`, `Stage5MessagesEndToEndTests`, `StepWrittenGrantTests`, terminal `PermissionTests`, `HttpPathConsentFidelityTests`, `PermissionAllowsTests`, `GrantMatchTests` (the `Match` choice goes), `SqliteAuthorizeDenialTests`, `PathAuthorizeTests`, `OsTrustTests`, `ExecuteVerbTests`, `OpenAiImageDenialTests`, `ActorPermissionStorageTests`, and `test/app/permission/`; 59 test files mention Permission in all. The coder lists each file as rewritten for the new gate or deleted. **Stays:** the place tests (LinkSpot, LinkLoop, LinkEntry, RealPathGate*, EntryGate, DeleteMoveWindow, the sub app containment and stores-shape probes), which test where a verb is judged and not who may.

**Stage 5**
- [ ] `module/on/event.cs:76-77`, the call event made for every action → the held action's `Event` (63).
- [ ] `event/clause/this.cs`: `_action`, the one action a clause event follows → the action the moment hands it (63).

**Stage 6**
- [ ] `signature/this.cs:105` `text Identity` → `Identity`; `this.Wire.cs:38` and `Ed25519.cs:205` read it through `ToString()` → the signed bytes cover the identity as it writes itself, and verify reads `PublicKey` at the NSec boundary (66).

## Not in this branch

- **The request and schedule doors.** runtime2 has no webserver and no scheduler (the timer module is a stopwatch). They set the actor's identity when they are built (41).
- plangOS's daemon as the root (a custom root, through settings).
- The identity module's consent asks and build's "Create new app?".
- A web caller's own grants: none are needed, since access follows the app (19).
- In the backlog: whether plang's own goals may start any program they name in full without an access (56); whether a user can change the root's `PermissionDenied` handler; the two ternaries on the folder in `actor/this.cs` (`:223`, `:232`; 49); renaming `Order` with `Compare` (35, in `todos.md`).

## OBP

| piece | pattern | check |
|---|---|---|
| an identity compares itself | 8, 12 | `Order` on Identity, the one answer; `Made` goes |
| the app's identities | naked collection, 12 | a list of their own type; its `Contains` answers resume and both `IsOwn`s |
| an actor's identity | 11, 12 | held by the actor, set by the start; its role answers until then; the System's loads itself on its first use |
| an app's key | 12 | the store in the folder's `.data` alone; `origin.Identity` goes |
| an app's birth | 10 | one birth method, folder and origin; a root's stores are its maker's say |
| the folder | data flows | a path passed on whole to the disk, which alone meets `System.IO`; no `.Absolute` |
| starting the requested app | 7 | one door, `app.start`, run by the Executor and by a daemon's step alike |
| who holds a path | 12, ABP "first wins" | each app answers for its own folder, walking up from the asker; no outsider decides |
| an access | 2, 8, 12 | exact or glob, decided at birth, each answers `Covers`; the list answers the check; the provider's answer goes on whole |
| `PermissionDenied` | 7, 12 | one app-wide event, the clause a step already has; the held action answers which event runs it, no `if` |
| who signed | 7, 12 | `%x!signature.identity%` alone, the Identity itself; it writes itself |
| the private key | 1, 11 | the Identity's own `[Store, Sensitive]` member, saved with it; a signature points at its signer by public key, so never writes it (83) |
| a sub app's kinds and actions | a run never writes what its app shares | its own layer, a lookup from the asking app (70) |
| the stores' folder | 2 | the stores' own kind of path, born from the internal `filesystem.store`; a path a step names is a file (71) |
| consent | 12 | `Ask(question)` answers y or n; no fake grant, nothing kept (73) |

## Collision check

Decisions 1–68 read against each other on 2026-12-17; 67 and 68 came out of this check (a row an archived identity signed). 69–73, from the coder's review, read against them the same day. Replaced: 3 by 19, 4's scheduled run by 26, 13 by 16, 15 by 14, 28 by 34, 38 by 47, 32's last sentence by 62, and 20's "the app's code reads and writes `.data`" by 71 (the table in `summary.md`). Earlier drafts this file no longer holds: the actor's identity as a door (41), a sub app on its parent's folder as a kind (49), `filesystem.machine` (50), `Request.goal` (65), and a signature's identity written as a bare key (66). Decisions 74–114 read against stages 4 and 5 on 2026-12-19: none collides; 114 keeps the gate's answer `PermissionDenied` and renames the two goals after it, and 109 puts the access setting at `app.module.access.setting`. This file says only what holds.

## For the coder

Push back on any verdict that looks wrong against real callers, and never silently keep a member. The order is 1, 2, 8, 7, 3, 6, 4, 9, 5, 10.
