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

1. **The Identity answers for itself.** `%Identity%` becomes the User's public Identity, with no fallback. Identity compares by public key (ordinal; a text is read as a key). The User's identity is answered by its door on the first ask: today's only door is the local start, which answers the app's own. The request and schedule doors are only a contract here (see Not in this branch).
2. **Each app's key is its folder's.** A sub app takes its parent's key only when it sits on the parent's folder. In its own folder it makes its own, in its own `.data`. Today a sub app with no stored identity takes its maker actor's `Identity ?? DefaultIdentity` (`actor/this.cs:234`, read at `identity/code/Default.cs:385`), so it can end up with a copy of the parent's key in its own store.
3. **The root app and "start app".** `Executor` makes the root app instead of the requested one, and the root app's key comes from settings in the user's app data folder. A NEW module action starts the requested app as the root's sub app, with the local-start door for its User. The command line's flags, variables and modes are the requested app's, not the root's. The requested app owns the terminal: today a sub app's input is EOF (`actor/this.cs:198-200`), so the root hands its terminal on. The C# tests already make every app under one parent rooted at `/` (`PLang.Tests/Shared/Parent.cs`), which is the same shape.
4. **Access by the app tree.** The gate answers yes in the app's folder (`.data` included). Elsewhere it answers yes for an access the app holds that names the app's key and covers the path and verb, unexpired and signed by the path's holder in the tree. Otherwise it throws `noaccess`. A NEW `access` item replaces the grant record's `Actor` with the app's public key; the expiry is the signature's. NEW `give access` signs one with the running app's key. The app keeps its accesses: for the session in memory, for days or for ever in its settings. The per-actor grant view, the roles' standing grants and the y/n/a question go (Demolition).
5. **`/system` handles `noaccess`.** A default binding in `os/system/event/` catches `noaccess` and sends the request to the parent app. Each app passes it up until the holder runs its handler, which is Ingi's HandleNoAccess as `/system`'s default. The access comes back down and the step runs again.
6. **A value says who signed it.** `%x!Identity%` is the signer of a value as a public Identity, verified first, as `%x!signature.identity%` already is (`type/item/signature/this.cs:90-102`); empty when unsigned.

## Tests (each red without its stage)

The plang proof is `start.goal`: one goal per stage, each behaviour a comment with the step that runs its test. C# pins what plang can't reach (the door, the tree walk, the signature check). Ingi's wording is high level, and the coder rewrites each test in plang that builds, keeping what it proves.

## Demolition (verdicts are the contract; order inside a stage is the coder's)

**Stage 1**
- [ ] `variable/list/system.cs:24-25`: `(Identity ?? DefaultIdentity)?.PublicKey` → the User's Identity object, no fallback.
- [ ] `actor/this.cs:125` `Identity { get; set; }`: the User's is answered by its door, never set. No production code sets it today; tests do (`ActorIdentityTests.cs:41,85`, `SubAppFullPassProbeTests.cs:99,131,139,149`). The identity store writes `System.Identity` as the handoff of an identity being made (`identity/code/Default.cs:31,74,175,216,341,345`, read at `origin/code.cs:67`). That handoff must keep working; the coder decides whether it moves into the store.

**Stage 2**
- [ ] `actor/this.cs:234` origin `Identity(app) => Identity ?? DefaultIdentity` → the parent app's System key when the sub app shares its folder, else none. This is the same rule `Goal` already uses at `:231-232`.

**Stage 4**
- [ ] `actor/permission/this.cs`: `_standing`, `_once`, `Stand`, both `Find`, `Stands`, `Allowing`, `Add`, `Revoke`, `Saved`, `Save` and the `ISetting<setting>` side. **Stays:** `Ask`, which is the consent door for the identity module (`identity/code/Default.cs:245-253`) and build's "Create new app?" (`module/build/this.cs:62`). Those are not access and not in this branch.
- [ ] `actor/permission/setting/this.cs`, the per-actor grant row → the app's access setting.
- [ ] `actor/role/this.cs:89-102` `Stand`, `role/system.cs:77-81`, `role/user.cs:115-116`. The roles keep `Name` and `In`.
- [ ] `type/item/permission/this.cs`: `Actor` (→ the app's public key), `Request(actor, …)`, `AllVerbs`. **Stays:** `Verbs`, `Match`, the glob, `PathMatches`, and its write/create.
- [ ] `path/this.Authorize.cs`: the `Ask` in `Authorize` (`:46-47`), `Keep`, `Request`, `Standing`'s stores refusal and `Permission.Find`, `IsInRoot`'s stores exclusion, and `Question` with its http override (`path/http/this.cs:116-119`). **Stays:** `Location`/`Spot`/`Loop`, `named` + `AskedByOs` + `Anchors` (what ships with plang naming its own path).
- [ ] `path/file/this.Operations.cs:448-556`: the bundled `Ask` (`:508`) and `Keep` per place (`:513`). The walk's per-entry check and `List`'s filter (`:148`) read the new gate. **Stays:** `:464`, the stores folder is never moved away.
- [ ] `error/PermissionDenied.cs` as the gate's answer → `noaccess`, carrying the path, the verbs and the app's key. **Stays** for `Ask`'s consent denials.
- [ ] Tests: the grant, consent and standing pins go with their code: `AuthorizeTests/` (ConsentAsk, AskAnswer, GrantKeep, PersistedGrantCannotOverrideStores, StoresFolder*), `StorageTests/`, `RoleStandingProbe`, `StoreStandingProbe`, `Standing`, `OsFolderGrantTests`, `MoveCopyBundledConsentTests`, `FileSystemPermissionFlowTests`, `Stage5MessagesEndToEndTests`, `StepWrittenGrantTests`, terminal `PermissionTests`, `HttpPathConsentFidelityTests`, and `test/app/permission/`. The coder lists each file as rewritten for the new gate or deleted. **Stays:** the place tests (LinkSpot, LinkLoop, LinkEntry, RealPathGate*, EntryGate, DeleteMoveWindow, the sub app containment and stores-shape probes), which test where a verb is judged and not who may.

## Not in this branch

- **The request and schedule doors.** runtime2 has no webserver and no scheduler (the timer module is a stopwatch). Stage 1 defines the door every run comes through, and these two plug in when they are built.
- plangOS's daemon as the root (a custom root, through settings).
- The identity module's consent asks and build's "Create new app?".
- A web caller's own grants: none are needed, since access follows the app (19).

## Open for Ingi (one at a time)

1. The root app's folder: the machine's root (`/`), so every app sits under it and the root holds what no app holds, with its store in the user's app data folder?
2. The os folder (`app.filesystem.os`, what ships with plang): every app reads and runs it without asking, and only the root writes it?
3. After the handler gives access, the step that threw runs again once (`call HandleNoAccess, then retry`, as `on.error` already can)?
4. URLs: an http path is outside every app, so its holder is the root. An app's first call to an API goes to the root, as it asks y/n/a today?

## OBP

| piece | pattern | check |
|---|---|---|
| an identity compares itself | 8, 12 | `Order` on Identity; no comparer beside it |
| the User's identity | 11, 12 | answered by its door on the first ask; no `if (external)`, the door is a different object |
| who holds a path | 12, ABP "first wins" | each app answers for its own folder, walking up from the asker; no outsider decides |
| the holder's key | 18 | read from the app in the tree, never handed down |
| an access | 12 | answers "do you cover this app, path and verb?" itself; the expiry is its signature's |
| the root's key | 11 | read from settings when the root first signs |

## Collision check

Decisions 1–30 read against each other: 3, 4 (scheduled), 13 and 15 are replaced (the table in `summary.md`). This file says only what holds.

## For the coder

Push back on any verdict that looks wrong against real callers, and never silently keep a member. The stage order is a proposal: 1 and 2 stand alone, and 4 needs 3 (the tree has to have a root).
