# identity — the architect's log

Plan: `.bot/identity/architect/plan/start.md`. Expected code for Ingi (not for the coder): `.bot/identity/architect/expected.md`.

The design was talked through with Ingi in Icelandic, one question at a time, on 2026-11-21, 11-24, 12-10 and 12-17. Each decision below holds his words or names who made it.

## Replaced decisions

| replaced | by | what changed |
|---|---|---|
| 3: a local permission is on the actor | 19 | access follows the app, never the actor |
| 4: scheduled → the User gets the app's identity | 26 | a scheduled run gets the identity of whoever set up the schedule |
| 13: the runtime accepts only the root's key | 16 | the app whose folder holds the path signs; the root signs only what lies outside every app |
| 15: an app run directly is its own root | 14 | the runtime always starts the root app first, so the requested app is never its own root |
| 28: who signed a value is `%price!Identity%` | 34 | who signed is `%price!signature.identity%` alone, an Identity instead of text; nothing is added to `data` |
| 38: resume asks `identities.Has(signature.Identity)`, archived ones excluded | 47 | resume asks the app's identities, a list of those in use, which answers with its own `Contains`; no `Has` or `Known`, no archived filter |

## 2026-11-21 and 11-24 — who is who

| # | decision | why | who |
|---|---|---|---|
| 1 | By default the private key lives in the app's `.data`; a provider may keep it elsewhere | "default uppsetning er að það lifi í .data en ekkert segir að provider geti ekki verið að fá hann utan apps" | Ingi |
| 2 | Apps travel through a plang app that leaves `.data` out by default (`system.sqlite` above all), not as a zipped folder | "Við gerum ráð fyrir að fólk er ekki að zippa app möppunni heldur nota plang app til að senda app á milli" | Ingi |
| 3 | ~~A local permission is on the actor~~ (replaced by 19) | Ingi's reading on 11-21 | Ingi |
| 4 | Console, window app and scheduled: the User gets the same identity as the System. External: the identity comes from that party, else empty. `%Identity%` is the User's, `%MyIdentity%` the System's. (Scheduled: replaced by 26) | "þegar við keyrum console/windowapp/scheduled þá fær user sama identity og system, þegar það er external þá kemur identity frá þeim aðila annars er það tómt" | Ingi |
| 5 | `%Identity%` and `%MyIdentity%` are the Identity object itself, and the Identity compares itself, so `if %Identity% is %MyIdentity%` works | "í nýja ætti þetta að vera objectið sjálft, en þannig að það virkar að gera * if %Identity% is %MyIdentity% then... þá kann Identity objectið að bera sig saman" | Ingi |
| 6 | The User gets no folder of its own in `.data` | "þetta með að user fái möppu, þá er svarið við því nei, eins og er" | Ingi |
| 7 | Export of a private key is always asked and is not part of this design | "jú alltaf á export þá er spurt. en þetta er ekki fundimental partur af architecture sem við erum að leysa" | Ingi |

## 2026-12-10 — access

| # | decision | why | who |
|---|---|---|---|
| 8 | External identity is optional, per request: a browser's first request comes unsigned, later ones signed once the JS has taken over. The app never fills its own identity in for a caller, so `if %Identity% is %MyIdentity%` is true only in a local run | "external identity er optional"; every browser has its own Identity, and `%MyIdentity%` never equals an external one unless the private key was exported | Ingi |
| 9 | The app may do anything in its own folder, whatever identity runs the code | "app-ið er með leyfi á möppuna sem það er í … kemur málinu ekki við hvaða identity er að keyra það" | Ingi |
| 10 | Outside its folder a step throws 'no access'. The runtime asks nobody: what handles the error decides. No handler: the error text goes up to the console, no question | "það er bara köstuð villa, hvað er gert við þá villu fer eftir því hvað er gert við þá villu" | Ingi |
| 11 | What a handler gets back is a signed access with an expiry, not y/n/a | "asksomebody gerir eitthvað, skilar signed access (ekki y/n/a) með expire" | Ingi |
| 12 | The access check guards the machine from an app (an app from someone else reading `/etc/passwd`) | "við þurfum þá einhvernvegin að fá signature frá computer eða root app til að signe-a að það sé í lagi" | Ingi |

## 2026-12-17 — keys, the root, the app tree

| # | decision | why | who |
|---|---|---|---|
| 13 | ~~The app's runtime knows the root's public key and refuses an access any other key signed~~ (replaced by 16) | "1. sammála" | Ingi |
| 14 | The runtime always starts the root app first, in C#; the root app starts the requested app as a sub app through a module call ("start app"). No goal: `os/Start.goal` starts the operating system (plangOS), not this | "já, lýst vel á það"; "hvað þarf til að starta appinu, er þetta ekki bara module kall í start app? þarf ekkert goal myndi ég segja, bara lína í c# kóða" | Ingi |
| 15 | ~~The app at the top of the cascade is the root; an app run directly is its own root~~ (replaced by 14) | "1. já" | Ingi |
| 16 | The app whose folder holds the path signs the access; the root signs everything outside every app. A request goes up the app tree until it reaches the path's holder, and the handler runs there | "hvað ef ég er með sub app b, sem vill fá les rétt að parent app A, þá er nóg fyrir parent app A að signa"; then "já" | Ingi |
| 17 | A signed access is bound to the key of the app it was given to: only that app can use it | "aðeins app B getur notað leyfið frá rótinni, því app B er eini sem á sinn private key" | Ingi |
| 18 | The runtime knows each app's key and folder from the app tree, never from what a parent says; each app answers for itself, the nearest holder first | "já, held það. hver layer svarar fyrir sig, það er obp leiðin. og abp meikar sense með því" | Ingi |
| 19 | Access follows the app only, never the actor (System or User) | "já" | Ingi |
| 20 | `.data` is part of the app's folder: the app's code reads and writes it whatever the actor. A direct GET of `/.data/…` is refused by the webserver's rule for dot folders, not by access. Closes the 11-21 inconsistency (console User may use `.data`, a web User may not) | "já" | Ingi |
| 21 | The root's key comes from settings. Default settings keep it in the user's OS app data folder (`%LocalAppData%\plang`, `~/.local/share/plang`, `~/Library/Application Support/plang`); a provider (a custom settings) may keep keys anywhere. The root app starts with it as its private key | "það kemur úr settings já, rótar appið byrjar með það sem sinn private key"; "já, notandans" | Ingi |
| 22 | By default `/system` binds the 'no access' error with a plang event and a goal decides; deleting that goal brings back 10's "error text, no question" | "system mappan ætti að binda á access request error með plang event"; "það á ennþá við, ef ég eyði út goal skránni í /system, en by default já þá ætti /system að ráða þessu" | Ingi |
| 23 | The handler's shape is Ingi's HandleNoAccess sketch (ask; no → throw; yes → for the session; a → for ever; a number of days through the LLM; give access) | his sketch, 2026-12-17, quoted in `plan/start.md` | Ingi |
| 24 | The User never signs: its identity is public only. Signing is always the System's, with the app's key | "identity á user er í raun aldrei með private key svo það getur aldrei signað neitt, signin kemur alltaf frá system" | Ingi |
| 25 | An app's key is the one in the `.data/system.sqlite` of the folder it sits on (default settings). A sub app in its own folder has its own key; a sub app on its maker's folder (a request app) uses the maker's | "já, lykill apps er alltaf sá sem er í .data/system.sqlite (þ.e. ef hann notar default implementationið af plang)" | Ingi |
| 26 | A scheduled run gets the identity of whoever set up the schedule: a local schedule the app's, a request's the caller's or empty | "já" | Ingi |
| 27 | `sign` in a goal using the app's key is no longer a concern: the app's key signs only what the app holds already | "já" (parked item dropped) | Ingi |
| 28 | ~~Who signed a value is the value's own property `%price!Identity%`; no `%ServiceIdentity%`~~ (replaced by 34) | "þá er spurning hvort það ætti bara vera %price!Identity%?"; "já" | Ingi |
| 29 | The design is ready in text; write it up, then draft code for Ingi to see | "já, í texta lýtur hún fyrir að vera tilbúin. Svo þú mátt skrifa þetta upp. Eftir að þú hefur skrifað upp, þá vilj ég að þú draftir kóða fyrir mig" | Ingi |
| 30 | Branch `identity` from runtime2 4fb4d5043 | 29 | architect |
| 31 | The root app is the OS root. How a path names it is path/file's, not this design's: in an app `- read /file.txt` is the app's own root (an app sees nothing outside itself by default), and `- read //read.txt` is the OS root, which throws noaccess and asks | "já, rótinn er /, … ef ég vil komast í rótina á stýrikerfinu þá væri það '- read //read.txt', sem myndi búa til noaccess og ask user. þetta er í path/file, og á ekki að tengjast identity" | Ingi |
| 32 | The plan's other open items are not identity questions, so they are dropped from "Open for Ingi". The os folder and URLs follow path/file as today, with 19 applied: every app reads and runs what ships with plang, and anything else outside its folder throws noaccess. Running the step again after the handler gives access is the coder's, through `on.error`'s retry | 31: asking path/file questions in the identity design was off its scope | architect |
| 33 | The expected code was rewritten to follow OBP before Ingi reads it. It shows only what we will do. The one change to a decision: 28's `%x!Identity%` would be a second door beside `%x!signature.identity%` and add to `data`, which is locked, so the proposal is that the signature's identity answers an Identity (settled in 34) | "varðandi kóða draugin, hversu vel ertu að fylgja obp? … byrjir að fara yfir obp fyrst, svo skal ég lesa" / "ég vil bara sjá það sem við ætlum að gera" | architect |
| 34 | Who signed a value is `%price!signature.identity%` alone: an Identity instead of text, verified first as today, so it compares by key. No `%price!Identity%`, and nothing is added to `data`. Another door can be added later if one is missed | "rétt höfum bara !signature.identity, við getum bætt við auka dyr ef okkur finnst það vanta í framtíðinni" | Ingi |

## 2026-12-17 — stage 1, from Ingi's comments on the expected code

| # | decision | why | who |
|---|---|---|---|
| 35 | Identity overrides the item's `Order`, which is kept as it is. Renaming it together with `Compare` is a todo (`Documentation/Runtime2/todos.md`, "small") | "lets keep Order for now, I get it why it is named that now, and we can do the Compare later" | Ingi |
| 36 | An identity compares with a text by reading the text as a public key. Identity ranks just above text (as tag does, `tag/this.cs:64`), so it drives, and its `Create` reads a text as a key. The compare is exact (ordinal) | "it needs to support text, so comparing identity with text, would mean that we are comparing two public keys" | Ingi |
| 37 | `Order`'s parameter is named `item`, for what it is | "why is it called 'other', rule is to called variables what they are" | Ingi |
| 38 | ~~Resume asks the identity store, `identities.Has(signature.Identity)`: is this one of this app's identities, archived ones excluded? Inside, each identity compares itself. `Made` goes~~ (replaced by 47) | "the identity should answer that"; "looks good" | Ingi |
| 39 | `%MyIdentity%` is the System's `Identity` (`context.App.actor.list.System.Identity`): the selected identity, whoever set it. `%Identity%` is `context.Actor.Identity`. `actor.DefaultIdentity` goes. The variable lambda's `asker` is named `context` | "should it not just be Actor.Identity, whichever Identity is loaded at the time? … should it not be asker.Actor.System.Identity?" | Ingi |
| 40 | The Identity owns its private key, and only the System's has one. The signer is handed the identity through its contract (`ISigning.SignAsync(action, identity)`) and signs with it, without looking up where keys are kept. The sign action hands it the System's | "isn´t it the identity that owns the private key and the signer does something with it? why does signer need to know where the private key is" | Ingi |
| 41 | No wrapper around the actor's identity: `public Identity? Identity { get; set; }`, set by whoever starts the run. The local start sets `user.Identity = system.Identity`, the same object. A request sets the signer or nothing. A schedule sets the identity of whoever set it up | "Wrapping identity into a door is smell" | Ingi |
| 42 | An object loads itself: the System's identity is loaded by its provider on its first use, never at start. Handing the object over loads nothing. No exception at start | "when the Identity is requested it should be loaded"; "it´s not my idea, it is obp. Each object is responsible for it self" | Ingi |
| 43 | `app.actor.system.identity` is not added. C# keeps `app.actor.list.System`, plang `%!app.actor["system"]%` | "lets not add app.actor.system.identity, lets keep what we have today" | Ingi |
| 44 | A step can't read or use the System's private key, though it holds the object: plang reaches only `[LlmBuilder]` members (`type/list/this.cs:362-387`), and every view a step writes through drops or masks `[Sensitive]`. Decision 24 holds | checked against the code after 41 | architect |
| 45 | A parameter that carries only the context is the context: `Has(Identity identity, actor.context.@this context)`. This applies to the identity provider's 13 `IContext action` parameters too (`IIdentity.cs`, `Default.cs`), which only read `.Context`, since the branch touches both files. The members that take a real action (`identity.Get` with its `Name`, `Default`, `Provider`) keep it | "IContext action, name it what is is, it is 'context', not action" | Ingi |
| 46 | Until someone sets an actor's identity, its role answers it: `get => _identity ??= Role.Identity(App)`. The System's role answers the app's selected identity, made on the first ask and loaded on its first use. A User's role answers none, never the app's | "yes, keep it like that" | Ingi |
| 47 | The app's identities are a list of their own type (the identity module's), held by the identity setting: the identities in use, the one the app signs as first. The archived ones are the setting's `Archived`, a list of their own. `IsDefault` and `IsArchived` go. Whether an identity is one of the app's is the list's `Contains`, each comparing itself, so resume and both `IsOwn`s give one answer. The identity code answers `List(context)` and `Default(context)` (made on a first run) in place of `LoadAll`, `Current` and `GetOrCreateDefaultAsync`. `list identities` answers the list itself, and `Public()` goes, since a step can't reach a key (44). No name ends in `Async` | "why does Known need to know about IsArchived? … obp pattern says .list"; "GetOrCreateDefaultAsync? What is the saying about noun+verbs in obp?"; "No need for Async in method names"; then "yes" | Ingi |
| 48 | Each system variable is its own class in `variable/list/system/` (`now`, `nowutc`, `guid`, `myidentity`, `identity`, and the two for `!app` and `!context`), its value handed to `DynamicData`'s constructor. The system list (`variable/list/system/this.cs`) holds one member per variable, each made on its first ask, selects by name with `this[name]` and lists them with `All`. The static `Table`, its row numbers, `Contains` and `Names` go | "static?? static is generally banned in obp. This name also \"Table\", wtf is that?"; then "yes, I like that" | Ingi |
| 49 | Stage 2 leaves a sub app on its parent's folder as it is: it opens the same `.data/setting/data.sqlite`, so in production it already has its parent's key. No origin kind and no `if` at birth. In tests its in-memory store is its own database, which is the store's design. The two ternaries in `actor/this.cs` (events `:223`, goals `:232`) predate the branch and go to the backlog as a missing reference, the folder | "does obp not mention that having a if statement indicates bad design? … you have sub and shared, not a fan"; then "yes" | Ingi |
| 50 | `app` has one birth method, its folder and its origin: `internal @this(string absolutePath, origin.@this origin)`. The public constructor and its `environment` go. A root's stores are where its maker says, `origin.code(wiring, store)`: the Executor's root at / keeps its stores in the user's app data folder (21), every other app in `<folder>/.data`, handed to the disk at birth. In tests, `Parent` names its stores once, and a test's own root goes through one helper in `PLang.Tests/Shared/` that hands `<folder>/.data`. This replaces the draft's `filesystem.machine` kind, which would have put every test root's store in app data. A change to the locked core | "why dont all apps have the same constructor, where each get the store if that is needed?"; "yes. … I think we need to create some wrapper in tests so we are not doing this 1707 times" | Ingi |
