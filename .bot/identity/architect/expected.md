# identity — expected code (for Ingi, never for the coder)

What I expect the coder to write, so Ingi can see the shape before any code exists. Each member is quoted from a file read on 2026-12-17 (file:line), or marked **NEW** with its body. Names and placement are proposals; the coder owns the implementation, and this file is compared with its work after it reports. Decision numbers are the log's (`summary.md`); pattern numbers are `Documentation/v0.2/obp-patterns.md`'s.

## OBP review of the first draft (2026-12-17)

The first draft (594c7d27d) broke OBP in 15 places. Each is fixed below.

| # | pattern / smell | where | what was wrong | fix |
|---|---|---|---|---|
| 1 | 12 second answer | 1a | "same key?" answered twice: `Identity.Made(signature)` (`identity.cs:56-57`) and the new `Order` | `Order` is the one answer. `Made` goes, and resume (`snapshot/resume.cs:67,70`) compares |
| 2 | 12 second answer, locked core | 6 | `%x!Identity%` on `data`, beside `%x!signature.identity%`, which already answers who signed and verifies first (`signature/this.cs:90-102`). And `data` is locked | one door: the signature's identity is an Identity. **This changes decision 28: Ingi's call** |
| 3 | 12 second answer, locked core | 1b, 2, 4 | "the app's identity" had four answers: `actor.DefaultIdentity`, `origin.Identity`, the `System.Identity` handoff, and a NEW `app.Key` (an `app` member, which is locked) | the folder's store answers (decision 25), read through the existing `DefaultIdentity`. `app.Key` and `origin.Identity` go. The handoff moves into the store's own make |
| 4 | 12 element answers, broken seal | 4b | `access.Allows(signed, …)` was handed its own carrier and read the signature off it | each answers its own part. The access answers who, where and what. The signature answers whether it has expired. The identity of the app the place is in answers whether it signed (pattern 8) |
| 5 | 2 kind at birth (boy scout) | 2 | `app.filesystem.root.Equals(App.filesystem.root) ? … : …` added a third copy of a ternary already at `actor/this.cs:223` and `:232` | a sub app on its parent's folder is a kind, decided once at its birth. It answers its events, its goals and its settings store |
| 6 | 2 kind at birth | 3a | a second filesystem constructor that took the store as a string | the root's disk is a kind. It is made by the one that knows it is the root: the code origin (`origin/code.cs:31`) |
| 7 | 7 one door | 3b | `root.Start(folder)` ("made, not running") sat beside the action: two doors, and a name that lies | the Executor runs the same `app.start` action. The command line's settings and variables ride in as its parameters |
| 8 | 7 one door | 4d | `new sign(Context){…}.Start()` started an action by its class | the composed door, as `signature/this.cs:97-98` starts verify |
| 9 | creative name | 3c, 4a, 4b, 4d | `Holder` and `To` are roles, `made` is an origin, and `Key` is an identity | `App(place)`, `Identity`, `app`. `Key` is gone (3) |
| 10 | locked core | 4b, 4c | `type/item/access` (a new core type), `app.access` (an `app` member) and `origin.Holder` | the access is the access module's type, as identity is the identity module's. An app's accesses are a row in its System's settings, as identities are (`Default.cs:288-309`). `App(place)` is the one core addition left, marked |
| 11 | data flows, clr leak | 3c, 4b | `Path!.Value.Absolute` was handed to a constructor, `access.Path` was a string, and the code called `PathMatches(place.Absolute)` | paths ride whole. The access's match answers whether it covers the place |
| 12 | flat copy | 4c | `NoAccess` carried the app's key, which is already in the context that handles it | the error carries the place and the verb |
| 13 | simple rule | 1a | `Rank 610` and a text read as a key, there only to compare with the signature's text key | gone with 2: both sides are Identities |
| 14 | simple rule | 5 | "each app on the way may refuse it", which was never decided | gone |
| 15 | 7 one door | 5 | `keep %access%`, a step beside the request | the request keeps what it gets, in the way the access says (session or saved) |

Two more errors in the first draft. It marked Identity's `Create` as NEW, but `ICreate<Identity>` already answers it (`type/item/ICreate.cs:40`). It also put the schedule door in "stage 6", but the scheduler is not in this branch.

**What held:**
- The two variables are objects with no fallback (8).
- The door is a birth fact, and the identity is read on its first ask (5, 11).
- The root key is read when the root first signs (11).
- The gate answers from the asker's own facts. The os folder and the trust of what ships with plang stay as today.

**Pre-existing, parked for Ingi:** `actor.DefaultIdentity` is on every actor, yet it answers the app's (the System's) identity. It does so by sync over async (`actor/this.cs:159-171`), and its name is glued. Its owner is the app (`app.identity`), but that would be a new `app` member, which is locked. So it stays where it is in this branch unless Ingi says otherwise.

## Stage 1 — the Identity answers for itself

### 1a. Identity compares itself by its public key (decision 5)

Today Identity has no `Order`, so the base answers by reference (`type/item/this.cs:179-180`), and every read of `%MyIdentity%` makes a new copy (`Public()`, `identity.cs:61-67`). So `%MyIdentity% == %MyIdentity%` is false. The builder already turns `if %Identity% is %MyIdentity%` into `==`: "`is` and `isnot` take only a type name; a value after "is" is `==`" (`os/system/modules/condition/if.notes.md:25`). So the whole change is on the Identity.

`PLang/app/module/identity/type/identity.cs`, **NEW**:

```csharp
/// <summary>The same identity when the public keys are, exactly: a key's case is part of it, so never the case-blind
/// text compare. The private key never takes part, so a public copy and the stored identity are the same identity. An
/// identity has no order, only same or not.</summary>
protected override ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this other,
    global::app.actor.context.@this context)
{
    // the crossing every Order starts with (guid/this.cs:87): the other side as this type. An identity is made from
    // nothing else, so anything else is Incomparable
    if (other is not Identity identity) return new(global::app.data.Comparison.Incomparable);
    return new(string.Equals(PublicKey, identity.PublicKey, System.StringComparison.Ordinal)
        ? global::app.data.Comparison.Equal : global::app.data.Comparison.NotEqual);
}
```

`Made` (`identity.cs:56-57`) goes. Resume asks the one answer (`snapshot/resume.cs:67,70`):

```csharp
if (await current.Compare(signature.Identity, Context) == global::app.data.Comparison.Equal) return null;
```

This needs stage 6, where `signature.Identity` is an Identity.

### 1b. The two variables are Identity objects, public only, with no fallback (decisions 5, 8, 24)

`PLang/app/type/item/variable/list/system.cs:21-25` today:

```csharp
("MyIdentity", system => new data.DynamicData("MyIdentity", asker => asker.Ok(asker.Actor.DefaultIdentity?.Public()), system._context)),
("Identity", system => new data.DynamicData("Identity",
    asker => asker.Ok((asker.Actor.Identity ?? asker.Actor.DefaultIdentity)?.PublicKey), system._context)),
```

After:

```csharp
// the app's own identity, public only: its key stays in the app's settings, and only the System signs with it
("MyIdentity", system => new data.DynamicData("MyIdentity", asker => asker.Ok(asker.Actor.DefaultIdentity?.Public()), system._context)),
// who signed what this run acts for, public only; empty when nobody signed. Never the app's own by default: the door
// the run came through answers it (1c)
("Identity", system => new data.DynamicData("Identity", asker => asker.Ok(asker.Actor.Identity), system._context)),
```

`Identity` changes in two ways. It answers the object instead of `.PublicKey` (text), and it has no `?? DefaultIdentity`. That fallback is what gives an unsigned web caller the app's identity.

### 1c. An actor's identity is answered by the door its run came through (decisions 4, 8, 24, 26)

`PLang/app/actor/this.cs:121-125` today:

```csharp
/// This actor's own identity. The system's is held by the identity store as the app's default once it is
/// resolved (<c>%MyIdentity%</c>); a user's or a service's is set by the HTTP/signing layer.
public Identity? Identity { get; set; }
```

After, with no setter. It is answered on the first ask (11), from a fact the actor is born with (5):

```csharp
/// <summary>Who this actor acts for, public only: an actor never signs as itself (signing is the System's, with the
/// app's key). Answered by the door the actor's run came through, on the first ask: a local start answers the app's
/// own identity, a request the identity that signed it, a schedule the identity of whoever set it up; none when nobody
/// signed.</summary>
public Identity? Identity => _door.Identity;   // NEW
```

`_door` is **NEW**. It is one reference the actor is born with, and each kind answers `Identity` itself. The kind's name is open:

| door | `Identity` answers | where it is born |
|---|---|---|
| a local start (console, window, the root starting the requested app; the System's own runs) | `App.actor.list.System.DefaultIdentity?.Public()` | stage 3's `app.start` |
| a request | the identity that signed it, or null | the webserver (not in runtime2 yet) |
| a schedule | the identity of the run that set it up, read when it was set up | the scheduler (not in runtime2 yet) |

There is no `if (external)`: the door is a different object, so the actor never asks where it came from.

Today, a sub app's actors read input that is EOF (`actor/this.cs:198-200`). Whether an app's actors own the terminal is also a fact of the way the app was started, so the local start answers that too. The origin's `Console => true` stops deciding it.

The setter's only production writer is the identity store, which uses it to hand over the identity it is making (`Default.cs:341,345`). That handoff moves into the store (stage 2).

## Stage 2 — each app's key is in its folder's store (decision 25)

Today the store's `Current` (`identity/code/Default.cs:379-388`) answers the stored default. When there is none, it answers `origin.Identity(app)`:
- the code origin answers `System.Identity`, the handoff the store itself set (`origin/code.cs:67`);
- an actor origin answers `Identity ?? DefaultIdentity` (`actor/this.cs:234`). That is the parent actor's identity, whatever folder the sub app sits in.

After, there is one answer: the store in the `.data` of the folder the app sits on. `origin.Identity` goes from the origin interface, from `origin/code.cs:67` and from `actor/this.cs:234`.

```csharp
// Default.cs, Current after: the stored default, else the one this make is storing now (its own row is signed with it
// on the way in, and that signing asks here). Nothing else
private async Task<data.@this<Identity>?> Current(IContext action)
{
    var (items, err) = await LoadAll(action);
    if (err != null) return null;
    if (items!.Find(i => i.IsDefault && !i.IsArchived) is { } row) return action.Context.Ok<Identity>(row);
    if (items.Exists(i => !i.IsArchived)) return null;
    return _identity.Value is { } identity ? action.Context.Ok<Identity>(identity) : null;
}

// NEW: the identity this flow is making, before its row is stored. It is the flow's, beside _inside (:357), never a
// field: the provider is shared by every app, and a run never writes an object its app shares
private readonly AsyncLocal<Identity?> _identity = new();
```

`Default.cs:341` becomes `_identity.Value = identity;` and `:345` becomes `_identity.Value = null;`.

**A sub app on its parent's folder** (finding 5, boy scout: `actor/this.cs` is touched). In production it already reads its parent's key, because it opens the same file (`actor/setting/this.cs:61`, `/.data/setting/data.sqlite` in its folder). While testing, each app's store is in memory (`:62`), so that sub app would make a key of its own. Three answers today come from the same ternary on the folder. Here they become one kind, decided where the folders are first compared, at the sub app's birth (`actor/this.cs:184`):

| question | a sub app on its parent's folder (NEW kind, name open) | a sub app in a folder of its own (the actor, as today) |
|---|---|---|
| its `system/event/` (today `:223`) | none of its own | its own |
| its goals (today `:232`) | its parent's, while it holds no code | none from its parent |
| its settings store | its parent's: the same `.data` | its own |

## Stage 3 — the root app and `app.start` (decisions 14, 21, 31)

### 3a. The root's disk is the machine's (`origin/code.cs:31`)

The code is the root app's origin, and the origin makes the app's disk. So the one that knows it is the root makes the root's disk:

```csharp
// today
public global::app.type.item.path.file.filesystem.@this Filesystem(string absolutePath) => new(absolutePath);
// after: the root app's disk is the machine's
public global::app.type.item.path.file.filesystem.@this Filesystem(string absolutePath) => new global::app.type.item.path.file.filesystem.machine(absolutePath);
```

`PLang/app/type/item/path/file/filesystem/machine.cs`, **NEW** (a kind, as the overlay already is through `protected @this(@this under)`, `filesystem/this.cs:26`):

```csharp
/// <summary>The machine's disk, as the root app reads it: / is the OS root (decision 31), and its stores, the root key
/// among them, are in the user's app data folder (decision 21), found on the first ask.</summary>
internal sealed class machine : @this
{
    internal machine(string folder) : base(folder)
        => _machine = new(() => Land(PathHelper.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "plang")));

    // %LocalAppData% on Windows, ~/.local/share on Linux, ~/Library/Application Support on macOS: .NET answers each
    private readonly Lazy<global::app.type.item.path.file.@this> _machine;
    internal override global::app.type.item.path.file.@this store => _machine.Value;
}
```

`store` (`filesystem/this.cs:38`) becomes `internal virtual`, and `Land` (`:41`) becomes `private protected`. Nothing else changes for the key. The root's settings live in its store (`<store>/setting/data.sqlite`), and its identity is read the first time the root signs.

### 3b. Executor (`PLang/Executor.cs:42-44`)

Today:

```csharp
var app = new global::app.@this(startupDirectory, wiring: global::app.Wiring.none);
global::app.@this.WireDefaultConsoleChannels(app.actor.list.System);
global::app.@this.WireDefaultConsoleChannels(app.actor.list.User);
```

After:

```csharp
// the machine's root app first (decision 14): the public constructor as today, at the OS root. Its origin is the code,
// so its disk is the machine's (3a)
var root = new global::app.@this("/", wiring: global::app.Wiring.none);
var context = root.actor.list.System.Context;
// the requested app is started by the root through the one door, the step a plangOS daemon runs (3c). The command line
// is parsed here, at the perimeter, as today; its settings and variables ride in as the action's parameters
return await new global::app.goal.step.action.composed.@this(
    new global::app.module.app.start(context) { Path = …, Goal = …, Setting = …, Variable = … }, context).Start(context);
```

### 3c. The action (`PLang/app/module/app/start.cs`, **NEW**)

```csharp
/// <summary>Starts the app in Path as a sub app of the app the step runs in, with the command line's settings and
/// variables, and runs its goal. Its actors' door is the local start: their identity is the app's own (decision 4),
/// and the terminal is theirs. In plangOS the daemon's goal is this step.</summary>
[Action("start")]
public partial class /* name open: C# refuses a class Start holding Start() */ : IContext
{
    /// <summary>The app's folder: under the app the step runs in (actor/this.cs:184-196 refuses anything else).</summary>
    public partial data.@this<global::app.type.item.path.@this>? Path { get; init; }
    public partial data.@this<global::app.goal.@this>? Goal { get; init; }   // as goal.call's Name (module/goal/call.cs:18)
    public partial data.@this<global::app.type.item.dict.@this>? Setting { get; init; }
    public partial data.@this<global::app.type.item.dict.@this>? Variable { get; init; }

    public async Task<data.@this> Start()
    {
        // the internal door (app/this.cs:326), with this app's System as the parent; NEW: the door takes the path whole
        var app = new global::app.@this(await Path!.Value(), Context.App.actor.list.System);
        // … Goal, Setting and Variable set on it, as Executor.Configure sets them today; then it runs (app/this.cs:492)
        return await app.Start();
    }
}
```

## Stage 4 — access by the app tree (decisions 9, 16–20)

### 4a. The app a path is in (`app/this.cs` and the origin interface, **NEW**, the one core addition: Ingi's yes)

```csharp
/// <summary>The app <paramref name="place"/> is in: this one when it is in its folder (.data included), else the app
/// its origin answers, up to the root, which answers for whatever reaches it. Each app answers for its own folder, the
/// nearest first (decision 18).</summary>
internal global::app.@this App(global::app.type.item.path.@this place)
    => place.IsUnder(filesystem.root).Value ? this : origin.App(place, this);
```

`origin.App(place, app)`: an actor origin answers `App.App(place)`, which is its own app asked the same. The code origin answers `app`, the root itself, so there is no null.

### 4b. The access (`PLang/app/module/access/type/access.cs`, **NEW**: the access module's type)

```csharp
/// <summary>Access to a path, given to one app. The signature on the Data that carries it says who gave it and until
/// when; the access says to whom, where and what. It replaces today's grant (type/item/permission/this.cs), whose
/// Actor goes with the per-actor grants.</summary>
[PlangType("access")]
public sealed class access : global::app.type.item.@this
{
    /// <summary>The app it is for, public key only: only that app can use it (decision 17).</summary>
    [Out, Store] public Identity Identity { get; }
    /// <summary>Where, and how the place is matched: exactly, or by a glob.</summary>
    [Out, Store] public global::app.type.item.path.@this Path { get; }
    [Out, Store] public Match Match { get; }
    [Out, Store] public IReadOnlySet<Verb> Verbs { get; }
    /// <summary>For the run only, never saved ("give access … for session").</summary>
    [Out, Store] public bool Session { get; }

    /// <summary>Whether it lets <paramref name="identity"/> <paramref name="verb"/> <paramref name="place"/>, by its own
    /// facts. Who signed it and until when are its signature's.</summary>
    internal async ValueTask<bool> Allows(Identity identity, global::app.type.item.path.@this place, Verb verb,
        global::app.actor.context.@this context)
        => Verbs.Contains(verb) && Match.Covers(Path, place)
           && await Identity.Compare(identity, context) == global::app.data.Comparison.Equal;
}
```

`Match.Covers` replaces today's `PathMatches` switch on the match (`permission/this.cs:101`). Each match is its own kind (exact, glob) that answers whether it covers the place (2).

An app's accesses are kept the way identities are: a row in its System's settings (`Default.cs:288-309`), read on its first ask. A session access is never saved, and the coder picks its layer. The gate reaches them through the access module's provider, as the actor reaches identities (`App.Code.Get<IIdentity>()`, `actor/this.cs:163`). The provider composes:

```csharp
// the access module's provider: one of this app's accesses lets it, its signature is not past its expiry, and it
// was signed by the app the place is in, whose own identity answers (decision 16)
internal async Task<bool> Allows(global::app.type.item.path.@this place, Verb verb, global::app.actor.context.@this context)
{
    var identity = context.App.actor.list.System.DefaultIdentity;
    var signer = context.App.App(place).actor.list.System.DefaultIdentity;
    foreach (var access in await Accesses(context))          // Data<access>, each signed by who gave it
        if (await (await access.Value())!.Allows(identity!, place, verb, context)
            && access.Signature is { } signature && !(await signature.Expired(context)).Value
            && await signer!.Compare(signature.Identity, context) == global::app.data.Comparison.Equal)
            return true;
    return false;
}
```

The signature's bytes are verified when the row is read, as a stored grant's are today (`filesystem-permission.md`, "Grant verification").

### 4c. The gate (`path/this.Authorize.cs:36-48`, `:67-81`)

Today the gate runs `Standing` (in root, the stores refusal, `Permission.Find`), then `named && AskedByOs`, then `actor.Permission.Ask(…y/n/a…)` and `Keep`.

After:

```csharp
private protected async Task<data.@this> Authorize(Verb verb, @this place, actor.context.@this context, bool named = false)
{
    // its own folder, .data included, whatever the actor; what ships with plang, read and run (decisions 9, 19, 20, 32)
    if (place.Standing(verb, context.Filesystem)) return context.Ok();
    // what ships with plang naming its own path: trusted, as today (:44)
    if (named && AskedByOs(context)) return context.Ok();
    // an access this app was given by the app the place is in (4b)
    var (access, _) = context.App.Code.Get<global::app.module.access.code.IAccess>();
    if (access != null && await access.Allows(place, verb, context)) return context.Ok();
    // nobody is asked: the error goes to whoever handles it (decision 10)
    return context.Error(new global::app.error.NoAccess(place, verb));
}

// in the app's folder (.data included now), or the os folder to read and run: no actor, no grant
internal bool Standing(Verb verb, file.filesystem.@this filesystem)
    => IsUnder(filesystem.root).Value && !IsUnder(filesystem.os).Value
       || IsUnder(filesystem.os).Value && verb is Verb.read or Verb.execute;
```

`NoAccess` is **NEW** (key `noaccess`, 403, carrying the place and the verb). It replaces `PermissionDenied` as the gate's answer. The actor is gone from every line.

### 4d. `give access` (`PLang/app/module/access/give.cs`, **NEW**)

```csharp
/// <summary>Gives an app access to a path, signed by this app's System with this app's key. Anyone may run it: an
/// access signed by an app the path is not in is refused where it is read (4b), so giving what isn't yours gives
/// nothing.</summary>
[Action("give")]
public partial class Give : IContext
{
    /// <summary>The app it is for: its identity, public only.</summary>
    public partial data.@this<Identity>? Identity { get; init; }
    public partial data.@this<global::app.type.item.path.@this>? Path { get; init; }
    public partial data.@this<global::app.type.item.list.@this>? Verbs { get; init; }
    /// <summary>For the run only, never saved.</summary>
    [Default(false)] public partial data.@this<global::app.type.item.@bool.@this>? Session { get; init; }
    /// <summary>How long it is good; none: for ever.</summary>
    public partial data.@this<global::app.type.item.duration.@this>? Expires { get; init; }

    public async Task<data.@this> Start()
    {
        // the carriers ride whole into the access's birth
        var access = new global::app.module.access.access(Identity, Path, Verbs, Session, Context);
        // signed with this app's key (Ed25519.cs:26-30), through the composed door (signature/this.cs:97-98 does the same for verify)
        return await new global::app.goal.step.action.composed.@this(
            new global::app.module.signing.sign(Context) { Data = Context.Ok(access), Expires = Expires }, Context).Start(Context);
    }
}
```

## Stage 5 — `/system` handles `noaccess` (decisions 16, 22, 23, 32)

```
os/system/event/NoAccess.goal          NEW: in every app
- on error key 'noaccess', call /system/access/Request, then retry

os/system/access/Request.goal          NEW: runs in the app that threw
- request access to %!error.path%, %!error.verb%

os/system/access/HandleNoAccess.goal   NEW: Ingi's sketch, runs in the app the path is in
* ask system 'Can he have access....', write to %result%
* if %result% == 'no' then throw no access
* if %result% == 'yes', then give access to %data.path% for session
* if %result% == 'a' then give access to %data.path% for ever
* system: what period of time does user want, user: %result%, scheme: {days:number}, write to %llmresult%
* give access to %path%, %llmresult.days%
```

`request access` (`PLang/app/module/access/request.cs`, **NEW**):

```csharp
/// <summary>Asks the app the path is in for access, for this app. Each app answers whether the path is in its folder
/// (4a), so the request reaches the nearest that holds it, up to the root (decisions 16, 18). That app runs its
/// /system/access/HandleNoAccess as its own System, so what it gives is signed with its key. What comes back is kept in
/// this app's accesses, as the access says.</summary>
[Action("request")]
public partial class Request : IContext
{
    public partial data.@this<global::app.type.item.path.@this>? Path { get; init; }
    public partial data.@this<global::app.type.item.list.@this>? Verbs { get; init; }

    public async Task<data.@this> Start()
    {
        var app = Context.App.App(await Path!.Value());
        // NEW door, the coder's (no goal.call into another app's context exists today): app's
        // /system/access/HandleNoAccess, run in app.actor.list.System.Context, handed the path, the verbs and this app's
        // identity. Its answer is a signed access or its error
        // … an error answers as it is; a signed access is added to this app's accesses (saved unless Session)
    }
}
```

The handler runs in the app the path is in, in that app's context. An inherited event would run in the asker's context and sign with the asker's key (`events.md:70`), so an inherited event can't be used here.

## Stage 6 — a value says who signed it (decision 28, pending Ingi: finding 2)

`%x!signature.identity%` already answers who signed, verified first (`type/item/signature/this.cs:90-102`). But it answers text (`:104-105`):

```csharp
/// <summary>The signing identity (public-key name).</summary>
public text Identity { get; }
```

After, with the same door and the same verify first:

```csharp
/// <summary>Who signed — <c>%x!signature.identity%</c>, public only, read only after the Data it signs verifies: an
/// Identity, so it compares by its key (1a).</summary>
public Identity Identity { get; }
```

On the wire a signature still carries the key as it is. The signature writes its identity as the key, and the coder checks this against the signing tests. Then `if %price!signature.identity% is %TrustedService%` compares by key, `Made` can go (1a), and nothing is added to `data`.

If Ingi keeps `%price!Identity%` as well, it is a second door to the same fact, and it is an addition to `data`, which is locked.
