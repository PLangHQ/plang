# identity

Traces to: the identity talk with Ingi, 2026-11-21 to 12-17, and decisions 1–30 in `.bot/identity/architect/summary.md`. Ingi: "já, í texta lýtur hún fyrir að vera tilbúin. Svo þú mátt skrifa þetta upp."

## Why

Two things in runtime2 don't hold up once a run can come from outside.

- **Who is asking is guessed.** `%Identity%` falls back to the app's own identity when the User has none (`type/item/variable/list/system.cs:24-25`). So an unsigned caller passes `if %Identity% is %MyIdentity%`. And the two variables are different kinds: `%MyIdentity%` is an object, `%Identity%` is text. Identity also has no comparison of its own, so `%MyIdentity% == %MyIdentity%` is false today.
- **Access is a question to whoever runs the code.** The gate asks the acting actor "y/n/a" and keeps the grant per actor, System or User (`path/this.Authorize.cs:46`, `actor/permission/this.cs`). That cannot carry a request from a web caller: the caller does not own the machine's disk. It also makes the console User and the web User differ at `.data`, which Ingi called inconsistent on 11-21.

The design answers both with one idea: **each app answers for itself, in a tree of apps**. Every app has its own key. Whoever holds a path signs access to it. The machine's root app holds whatever no app holds. Ingi's longer aim behind this, plangOS (a daemon that starts apps), is the reason the root is an app and not a setting; *anything deeper is Ingi's to add.*

## The design

**Keys.** An app's key is the one in the `.data/system.sqlite` of the folder it sits on (decision 25; default settings, and a provider may keep keys anywhere, 21). A sub app in its own folder has its own key. A sub app on its parent's folder (a test's sub app, a request app) has the parent's. The root app's key comes from settings, kept by default in the user's OS app data folder (`%LocalAppData%\plang`, `~/.local/share/plang`, `~/Library/Application Support/plang`; 21).

**Identity.** Only the System signs, always with the app's key (24; it already does, `signing/code/Ed25519.cs:26-30`). The User's identity is public only, and the door its run came through answers it (4, 8, 26):

| the run came through | `%Identity%` |
|---|---|
| a local start (console, window, the root starting the requested app) | the app's own, so `%Identity%` is `%MyIdentity%` |
| a request | whoever signed it, else empty |
| a schedule | whoever set the schedule up |

`%Identity%` and `%MyIdentity%` are Identity objects, and an Identity compares itself by its public key (5). Who signed a value is `%x!Identity%`, and there is no `%ServiceIdentity%` (28).

**Access.** Access follows the app, never the actor (19).
- In its own folder, `.data` included, an app needs no access (9, 20). A direct GET of `/.data/…` is the webserver's dot-folder rule, not access (20).
- Outside it, the step throws `noaccess` (10). The runtime asks nobody.
- By default `/system` binds that error and a goal decides (22). Delete that goal and the error text goes up to the console, with no question (10, 22).
- The request goes up the app tree to the path's holder: the app whose folder the path is in, else the root (16). Each app answers "is this path in my folder?" for itself, the nearest first (18).
- The holder's handler (Ingi's sketch, 23) asks its person and gives access. That is a signed access with an expiry, not y/n/a (11).
- An access is bound to the public key of the app it was given to, so only that app can use it (17). The runtime checks it against the holder's key, which it finds in the app tree, never from what a parent says (18).

```
- read /etc/passwd, write to %pws%        / throws noaccess, /system catches it
* on key: 'noaccess', call HandleNoAccess

HandleNoAccess                            / Ingi's sketch, runs at the path's holder
* ask system 'Can he have access....', write to %result%
* if %result% == 'no' then throw no access
* if %result% == 'yes', then give access to %data.path% for session
* if %result% == 'a' then give access to %data.path% for ever
* system: what period of time does user want, user: %result%, scheme: {days:number}, write to %llmresult%
* give access to %path%, %llmresult.days%
```

**Start.** The runtime always starts the root app first, in C#. The root app starts the requested app as a sub app through one module call ("start app"), with no goal (14). `os/Start.goal` starts plangOS and is not part of this.

## Stages

The expected code for each stage, and the OBP review of its first draft, are in `expected.md`. That file is Ingi's, never the coder's.

1. **The Identity answers for itself.** `%Identity%` becomes the actor's public Identity, with no fallback. Identity compares itself with another identity by public key (ordinal, pattern 8), and `Identity.Made` goes, since there is one answer to "same key?". An actor's identity is answered on the first ask by the door its run came through, which is a fact the actor is born with. Today's only door is the local start, which answers the app's own identity and owns the terminal. The request and schedule doors are only a contract here (see Not in this branch).
2. **Each app's key is in its folder's store.** The identity store answers from the `.data` the app sits on, and nothing else. `origin.Identity` goes, and with it the parent actor's `Identity ?? DefaultIdentity` (`actor/this.cs:234`). The handoff of the identity being made moves from `System.Identity` into the store's own flow. A sub app on its parent's folder becomes a kind decided at its birth (pattern 2). It answers its events, its goals (today two ternaries, `actor/this.cs:223,232`) and its settings store, which is its parent's, so a test's sub app has its parent's key, as production already does through the same file.
3. **The root app and `app.start`.** `Executor` makes the root app at the OS root. Its origin, the code, makes its disk the machine's, whose store is the user's app data folder (`filesystem.machine`). The root then starts the requested app as a sub app through a NEW action, `app.start`, run through the composed door. That is the same step a plangOS daemon would run. The command line's settings and variables are its parameters, and they are the requested app's, not the root's. The C# tests already make every app under one parent rooted at `/` (`PLang.Tests/Shared/Parent.cs`), which is the same shape.
4. **Access by the app tree.** The gate answers yes in the app's folder (`.data` included) and for reading and running the os folder. Elsewhere it asks the access module whether the app was given an access by the app the place is in (NEW `App(place)` on the app and its origin, each app answering for its own folder; the one core addition, for Ingi's yes). Otherwise it throws `noaccess` (the place and the verb). `access` is the access module's type: it names the app's identity, the path, the match and the verbs, and whether it is for the session only. Its signature says who gave it and until when. It replaces `type/item/permission`. NEW `give access` signs one with the running app's key. An app's accesses are a row in its System's settings, as identities are. The per-actor grant view, the roles' standing grants and the y/n/a question go (Demolition).
5. **`/system` handles `noaccess`.** A default binding in `os/system/event/` catches `noaccess` and runs `request access`. That finds the app the path is in, runs that app's `/system/access/HandleNoAccess` in that app's context (Ingi's sketch), and keeps the access it gives. The step then runs again through `on.error`'s retry.
6. **A value says who signed it.** `%x!signature.identity%`, which already verifies first (`type/item/signature/this.cs:90-102`), answers an Identity instead of text, so it compares by key. **Pending Ingi:** decision 28's `%x!Identity%` would be a second door to the same fact and an addition to `data`, which is locked.

## Tests (each red without its stage)

The plang proof is `start.goal`: one goal per stage, each behaviour a comment with the step that runs its test. C# pins what plang can't reach (the door, the tree walk, the signature check). Ingi's wording is high level, and the coder rewrites each test in plang that builds, keeping what it proves.

## Demolition (verdicts are the contract; order inside a stage is the coder's)

**Stage 1**
- [ ] `variable/list/system.cs:24-25`: `(Identity ?? DefaultIdentity)?.PublicKey` → the User's Identity object, no fallback.
- [ ] `actor/this.cs:125` `Identity { get; set; }`: answered by the actor's door, never set. Tests set it (`ActorIdentityTests.cs:41,85`, `SubAppFullPassProbeTests.cs:99,131,139,149`); they move to a door.
- [ ] `identity.cs:56-57` `Made`: `Order` answers "same key?", and resume (`snapshot/resume.cs:67,70`) compares.
- [ ] `actor/this.cs:198-200` origin `Console => true` deciding the terminal: the door answers it.

**Stage 2**
- [ ] `origin.Identity`: from the origin interface, `origin/code.cs:67` and `actor/this.cs:234`. The identity store answers from its own `.data` alone.
- [ ] `System.Identity` as the handoff of the identity being made (`identity/code/Default.cs:31,74,175,216,341,345`) → the store's own flow, an `AsyncLocal` beside `_inside` (the provider is shared by every app).
- [ ] `actor/this.cs:223-224` and `:231-232`, the two ternaries on the folder → the sub-app-on-its-parent's-folder kind.

**Stage 4**
- [ ] `actor/permission/this.cs`: `_standing`, `_once`, `Stand`, both `Find`, `Stands`, `Allowing`, `Add`, `Revoke`, `Saved`, `Save` and the `ISetting<setting>` side. **Stays:** `Ask`, which is the consent door for the identity module (`identity/code/Default.cs:245-253`) and build's "Create new app?" (`module/build/this.cs:62`). Those are not access and not in this branch.
- [ ] `actor/permission/setting/this.cs`, the per-actor grant row → the app's access setting.
- [ ] `actor/role/this.cs:89-102` `Stand`, `role/system.cs:77-81`, `role/user.cs:115-116`. The roles keep `Name` and `In`.
- [ ] `type/item/permission/this.cs` → the access module's `access` type. `Actor` becomes the app's identity. `PathMatches`'s switch on the match becomes each match answering whether it covers the place (pattern 2). `Verb` and `Match` stay, since the gate speaks them.
- [ ] `path/this.Authorize.cs`: the `Ask` in `Authorize` (`:46-47`), `Keep`, `Request`, `Standing`'s stores refusal and `Permission.Find`, `IsInRoot`'s stores exclusion, and `Question` with its http override (`path/http/this.cs:116-119`). **Stays:** `Location`/`Spot`/`Loop`, `named` + `AskedByOs` + `Anchors` (what ships with plang naming its own path).
- [ ] `path/file/this.Operations.cs:448-556`: the bundled `Ask` (`:508`) and `Keep` per place (`:513`). The walk's per-entry check and `List`'s filter (`:148`) read the new gate. **Stays:** `:464`, the stores folder is never moved away.
- [ ] `error/PermissionDenied.cs` as the gate's answer → `noaccess`, carrying the place and the verb (the app is the context's). **Stays** for `Ask`'s consent denials.
- [ ] Tests: the grant, consent and standing pins go with their code: `AuthorizeTests/` (ConsentAsk, AskAnswer, GrantKeep, PersistedGrantCannotOverrideStores, StoresFolder*), `StorageTests/`, `RoleStandingProbe`, `StoreStandingProbe`, `Standing`, `OsFolderGrantTests`, `MoveCopyBundledConsentTests`, `FileSystemPermissionFlowTests`, `Stage5MessagesEndToEndTests`, `StepWrittenGrantTests`, terminal `PermissionTests`, `HttpPathConsentFidelityTests`, and `test/app/permission/`. The coder lists each file as rewritten for the new gate or deleted. **Stays:** the place tests (LinkSpot, LinkLoop, LinkEntry, RealPathGate*, EntryGate, DeleteMoveWindow, the sub app containment and stores-shape probes), which test where a verb is judged and not who may.

## Not in this branch

- **The request and schedule doors.** runtime2 has no webserver and no scheduler (the timer module is a stopwatch). Stage 1 defines the door every run comes through, and these two plug in when they are built.
- plangOS's daemon as the root (a custom root, through settings).
- The identity module's consent asks and build's "Create new app?".
- A web caller's own grants: none are needed, since access follows the app (19).

## Settled after the write-up

- **The root app is the OS root (31).** How a path names it belongs to path/file: in an app `/file.txt` is the app's own root, and `//read.txt` is the OS root (noaccess, then the ask).
- **path/file as today, with 19 applied (32).** Every app reads and runs the os folder, which is what ships with plang. Anything else outside the app's folder, URLs included, throws noaccess and goes to its holder.
- **Running the step again** after the handler gives access is the coder's, through `on.error`'s retry (32).

## OBP

| piece | pattern | check |
|---|---|---|
| an identity compares itself | 8, 12 | `Order` on Identity, the one answer; `Made` goes |
| an app's key | 12 | the store in the folder's `.data` alone; `origin.Identity` goes |
| a sub app on its parent's folder | 2 | a kind decided at its birth; no ternary on the folder |
| the root's disk | 2 | made by the code origin, which knows it is the root |
| starting the requested app | 7 | one door, `app.start`, run by the Executor and by a daemon's step alike |
| the User's identity | 11, 12 | answered by its door on the first ask; no `if (external)`, the door is a different object |
| who holds a path | 12, ABP "first wins" | each app answers for its own folder, walking up from the asker; no outsider decides |
| the holder's key | 18 | read from the app in the tree, never handed down |
| an access | 12, 8 | answers who, where and what itself; its signature answers whether it has expired; the identity of the app the place is in answers whether it signed |
| where accesses live | locked core | the access module's type and a settings row, as identity's; `App(place)` is the one core addition |
| the root's key | 11 | read from settings when the root first signs |

## Collision check

Decisions 1–30 read against each other: 3, 4 (scheduled), 13 and 15 are replaced (the table in `summary.md`). This file says only what holds.

## For the coder

Push back on any verdict that looks wrong against real callers, and never silently keep a member. The stage order is a proposal: 1 and 2 stand alone, and 4 needs 3 (the tree has to have a root).
