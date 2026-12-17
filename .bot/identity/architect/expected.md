# identity — expected code (for Ingi, never for the coder)

What I expect the coder to write, so Ingi can see the shape before any code exists. Each member is quoted from a file read on 2026-12-17 (file:line), or marked **NEW** with its body. Names and placement are proposals; the coder owns the implementation, and this file is compared with its work after it reports.

Decision numbers are the log's (`summary.md`).

## Stage 1 — the Identity answers for itself

### 1a. Identity compares itself by its public key (decision 5)

Today Identity has no `Order`, so the base answers by reference (`type/item/this.cs:179-180`), and every read of `%MyIdentity%` makes a new copy (`Public()`, `identity.cs:61-67`): `%MyIdentity% == %MyIdentity%` is false. The builder already turns `if %Identity% is %MyIdentity%` into `==`: "`is` and `isnot` take only a type name; a value after "is" is `==`" (`os/system/modules/condition/if.notes.md:25`). So the whole change is on the Identity.

`PLang/app/module/identity/type/identity.cs`, **NEW** members:

```csharp
/// <summary>An identity drives a comparison with a text: the text is read as a public key (a key kept in a
/// table as text compares with %Identity%).</summary>
public override int Rank => 610; // NEW: above text (100); the coder picks its row on the ×10 table

/// <summary>The same identity when the public keys are, exactly: a key's case is part of it, so never the
/// case-blind text compare. A text is read as a public key. The private key never takes part, so a public copy
/// and the stored identity are the same identity.</summary>
protected override ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this other,
    global::app.actor.context.@this context)
{
    // coerced through the crossing, as text does (text/this.cs:477): an identity, or a text read as a key
    var key = (other as Identity ?? Create(other, Type))?.PublicKey;
    if (key == null) return new(global::app.data.Comparison.Incomparable);
    return new(string.Equals(PublicKey, key, System.StringComparison.Ordinal)
        ? global::app.data.Comparison.Equal : global::app.data.Comparison.NotEqual);
}
```

`Create(other, Type)` is NEW too: the crossing's arm that reads a text as a public key (`text t => new Identity(type) { PublicKey = … }`), fitted to the existing `ICreate<TSelf>` shape (`type/item/ICreate.cs:28-40`). An identity has no order, only same or not same, so `<` on two identities stays Incomparable.

`Made` (`identity.cs:56-57`) asks the same question of a signature's key. It stays, and could read `Order`'s rule, so "the same key" is answered in one place.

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
// who signed what this run acts for, public only; empty when nobody signed. Never the app's own by default:
// the door the run came through answers it (1c)
("Identity", system => new data.DynamicData("Identity", asker => asker.Ok(asker.Actor.Identity), system._context)),
```

Two changes in `Identity`: the object instead of `.PublicKey` (text), and no `?? DefaultIdentity`. The fallback is what gives an unsigned web caller the app's identity.

### 1c. The User's identity is answered by the door it came through (decisions 4, 8, 24, 26)

`PLang/app/actor/this.cs:121-125` today:

```csharp
/// This actor's own identity. The system's is held by the identity store as the app's default once it is
/// resolved (<c>%MyIdentity%</c>); a user's or a service's is set by the HTTP/signing layer.
public Identity? Identity { get; set; }
```

After: the User holds no private key, and its identity is asked of what the run came through, on the first ask (pattern 11), never set at birth:

```csharp
/// <summary>Who this actor acts for, public only: a User never signs (signing is the System's, with the app's
/// key). Answered by the door the actor's run came through, on the first ask: a local start answers the app's
/// own identity, a request the identity that signed it, a schedule the identity of whoever set it up; none
/// when nobody signed.</summary>
public Identity? Identity => _door.Identity; // NEW: `_door` is what made the run (see below)
```

`_door` is **NEW** and the shape is the coder's to choose. It is one reference the actor is born with (the start, the request, the schedule), and each kind answers `Identity` itself:

| door | `Identity` answers | where it is born |
|---|---|---|
| a local start (console, window, the root app starting the requested app) | `App.actor.list.System.DefaultIdentity?.Public()` | stage 3's "start app" |
| a request | the identity that signed it, or null | the webserver (not in runtime2 yet) |
| a schedule | the `Identity` of the run that set it up, read when it was set up | the scheduler (stage 6) |

No `if (external)`: the door is a different object, so the User never asks where it came from.

## Stage 2 — each app's key is its folder's (decision 25)

`PLang/app/actor/this.cs:234` today, which the identity store reads when the app's own store holds no identity (`identity/code/Default.cs:385`):

```csharp
Identity? global::app.origin.@this.Identity(global::app.@this app) => Identity ?? DefaultIdentity;
```

That is the parent actor's identity whatever folder the sub app sits in. When the parent actor is a User it has no private key (decision 24), and in its own folder the sub app stores a copy of the parent's key.

After, the same rule `Goal` already uses two lines above (`:231-232`):

```csharp
// a sub app on its parent's folder is the same app in another run: the same .data, so the same key. In a folder of
// its own it has a key of its own: none here, and the identity store makes one in its own .data on the first ask
Identity? global::app.origin.@this.Identity(global::app.@this app)
    => app.filesystem.root.Equals(App.filesystem.root) ? App.actor.list.System.DefaultIdentity : null;
```

It is the parent **app's** key (its System's), never the asking actor's. `origin/code.cs:67` (the root's origin answering the identity being made) stays.

## Stage 3 — the root app and "start app" (decisions 14, 21)

### 3a. The root's folders (`type/item/path/file/filesystem/this.cs:18-23`)

Today a filesystem is one folder: root = the folder, store = folder/.data. **NEW** constructor for the root app:

```csharp
/// <summary>The machine's disk as the root app reads it: what / is is the machine's root, so every app sits under it,
/// and the root's stores, its key among them, are in the user's app data folder, never in a folder an app sits in.</summary>
public @this(string folder, string store)
{
    _root = new(() => Land(folder));
    _os = new(() => Land(PathHelper.GetFullPath(PathHelper.Combine(AppContext.BaseDirectory, "os"))));
    _store = new(() => Land(store));
}
```

The user's app data folder is `Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)` + `plang`. .NET answers `%LocalAppData%` on Windows, `~/.local/share` on Linux and `~/Library/Application Support` on macOS, so it is one line for every OS. The root's folder (`/`) is open question 1. On Windows each drive has its own root, so the coder and Ingi settle that before stage 3.

Nothing else changes for the key. The root app is an app whose stores folder is the app data folder, so its settings (`<store>/setting/data.sqlite`, `actor/setting/this.cs:57-64`) and the identity in them are where decision 21 says. They are read the first time the root signs.

### 3b. Executor (`PLang/Executor.cs:42-44`)

Today:

```csharp
var app = new global::app.@this(startupDirectory, wiring: global::app.Wiring.none);
global::app.@this.WireDefaultConsoleChannels(app.actor.list.System);
global::app.@this.WireDefaultConsoleChannels(app.actor.list.User);
```

After:

```csharp
// the machine's root app first (decision 14); the requested app is its sub app, started through the root
var root = global::app.@this.Root(wiring: global::app.Wiring.none);          // NEW
var app = await root.Start(startupDirectory);                                  // NEW: made, not yet running
global::app.@this.WireDefaultConsoleChannels(app.actor.list.System);           // the requested app owns the terminal
global::app.@this.WireDefaultConsoleChannels(app.actor.list.User);
// … Configure as today, on `app`: flags, variables and modes are the requested app's
```

### 3c. The module action (`PLang/app/module/app/start.cs`, **NEW**)

```csharp
/// <summary>Starts the app in <c>Path</c> as a sub app of the app the step runs in, and runs its Start goal. Its
/// User's identity is the local start's: the app's own (decision 4). In plangOS the daemon's goal is this step.</summary>
[Action("start")]
public partial class start : IContext
{
    /// <summary>The app's folder: under the app the step runs in.</summary>
    public partial data.@this<global::app.type.item.path.@this>? Path { get; init; }

    public async Task<data.@this> Start()
    {
        // the internal door (app/this.cs:326), made by this app's System: it is the parent, and the sub app's
        // folder must be under it (actor/this.cs:184-196 already refuses anything else)
        var made = new global::app.@this(Path!.Value.Absolute, Context.App.actor.list.System);
        return await made.Start();
    }
}
```

`root.Start(folder)` in 3b is the same door without the run, so the Executor can configure before it starts.

## Stage 4 — access by the app tree (decisions 9, 16–20)

### 4a. Who holds a path (`app/this.cs`, **NEW**)

```csharp
/// <summary>The app that holds <paramref name="place"/>: this one when the place is in its folder (.data included),
/// else the app above asked the same, up to the root, which holds what no app does. Each app answers for its own
/// folder, the nearest first (decision 18): nothing is handed down, so no parent can name another holder.</summary>
internal global::app.@this Holder(global::app.type.item.path.@this place)
    => place.IsUnder(filesystem.root).Value ? this : origin.Holder(place) ?? this;
```

`origin.Holder` is **NEW** on the origin interface (`origin/this.cs`): a sub app's origin (its parent's actor) answers `App.Holder(place)`; the code origin (the root's) answers null, so the root holds it.

### 4b. The access (`PLang/app/type/item/access/this.cs`, **NEW**, replaces the grant record's `Actor`)

```csharp
/// <summary>Access to a path, given to one app: signed by the path's holder, good until its signature expires.
/// Same shape as today's grant (type/item/permission/this.cs: Path, Verbs, Match, the glob) but for an app's key,
/// never an actor's name.</summary>
[global::app.Attributes.PlangType("access")]
public sealed class @this : global::app.type.item.@this
{
    /// <summary>The app it was given to, public key only: only that app can use it (decision 17).</summary>
    [Out, Store] public Identity To { get; }
    [Out, Store] public string Path { get; }
    [Out, Store] public IReadOnlySet<Verb> Verbs { get; }
    [Out, Store] public Match Match { get; }

    /// <summary>Whether this access, as <paramref name="signed"/> carries it, lets <paramref name="app"/>
    /// <paramref name="verb"/> <paramref name="place"/>: it names the app's key, covers the place and the verb, and
    /// its signature is the holder's and unexpired.</summary>
    internal async Task<bool> Allows(global::app.data.@this signed, global::app.@this app,
        global::app.type.item.path.@this place, Verb verb, global::app.actor.context.@this context)
    {
        if (await To.Compare(app.Key, context) != global::app.data.Comparison.Equal) return false;  // another app's
        if (!PathMatches(place.Absolute) || !Verbs.Contains(verb)) return false;
        if (signed.Signature is not { } signature || (await signature.Expired(context)).Value) return false;
        return app.Holder(place).Key.Made(signature);   // only the holder's key counts (decision 16)
    }
}
```

`app.Key` is **NEW** shorthand for the app's public identity (today `actor.list.System.DefaultIdentity?.Public()`). The verify of the signature's bytes runs where the access is read, as a stored grant's does today (`filesystem-permission.md` "Grant verification").

### 4c. The gate (`path/this.Authorize.cs:36-48`, `:67-76`)

Today: `Standing` (in root / stores refusal / `Permission.Find`), then `named && AskedByOs`, then `actor.Permission.Ask(…y/n/a…)` and `Keep`. After:

```csharp
private protected async Task<data.@this> Authorize(Verb verb, @this place, actor.context.@this context, bool named = false)
{
    // its own folder, .data included: whatever the actor (decisions 9, 19, 20)
    if (place.IsUnder(context.Filesystem.root).Value && !place.IsUnder(context.Filesystem.os).Value) return context.Ok();
    // what ships with plang: every app reads and runs it (open question 2)
    if (place.IsUnder(context.Filesystem.os).Value && verb is Verb.read or Verb.execute) return context.Ok();
    // a goal that ships with plang naming its own path: trusted by its origin, as today
    if (named && AskedByOs(context)) return context.Ok();
    // an access this app holds, signed by the place's holder
    if (await context.App.access.Allows(place, verb, context)) return context.Ok();
    // nobody is asked: the error goes to whoever handles it (decision 10)
    return context.Error(new global::app.error.NoAccess(place, verb, context.App.Key));
}
```

`context.App.access` is **NEW**: the app's accesses. Session ones are in memory and the rest are in its settings, read on the first ask, each a signed `access`. `Allows` asks each one (4b). `NoAccess` is **NEW** (key `noaccess`, 403, carrying the place, the verb and the app's key) and replaces `PermissionDenied` as the gate's answer. The actor is gone from every line.

### 4d. `give access` (`PLang/app/module/access/give.cs`, **NEW**)

```csharp
/// <summary>Gives an app access to a path: made and signed by this app's System, with this app's key, good until
/// Expires (none: for ever). Anyone may run it; an access signed by an app that does not hold the path is refused
/// where it is read (4b), so giving what you don't hold gives nothing.</summary>
[Action("give")]
public partial class give : IContext
{
    public partial data.@this<Identity>? To { get; init; }            // the app it is for
    public partial data.@this<global::app.type.item.path.@this>? Path { get; init; }
    public partial data.@this<global::app.type.item.list.@this>? Verbs { get; init; }
    public partial data.@this<global::app.type.item.duration.@this>? Expires { get; init; }

    public async Task<data.@this> Start()
    {
        var access = new global::app.type.item.access.@this(/* To, Path, Verbs, exact */);
        // the sign action already takes an expiry (signing/sign.cs:20) and signs with the app's key (Ed25519.cs:26)
        return await new global::app.module.signing.sign(Context) { Data = Context.Ok(access), Expires = Expires }.Start();
    }
}
```

## Stage 5 — `/system` handles `noaccess` (decisions 16, 22, 23)

```
os/system/event/NoAccess.goal      NEW: binds the error in every app
- on error key 'noaccess', call /system/access/Request, then retry        / retry: open question 3

os/system/access/Request.goal      NEW
- request access to %!error.path%, %!error.verbs%, write to %access%      / NEW action, below
- keep %access%                                                           / for the session, or in the settings

os/system/access/HandleNoAccess.goal   NEW: Ingi's sketch, run at the holder
* ask system 'Can he have access....', write to %result%
* if %result% == 'no' then throw no access
* if %result% == 'yes', then give access to %data.path% for session
* if %result% == 'a' then give access to %data.path% for ever
* system: what period of time does user want, user: %result%, scheme: {days:number}, write to %llmresult%
* give access to %path%, %llmresult.days%
```

`request access` (`PLang/app/module/access/request.cs`, **NEW**):

```csharp
/// <summary>Asks the path's holder for access for this app. The request goes up the tree app by app. Each app on the
/// way that does not hold the path may refuse it (its event; by default it passes it on). The holder runs its
/// /system/access/HandleNoAccess as its own System, so what it gives is signed with its key.</summary>
public async Task<data.@this> Start()
{
    var holder = Context.App.Holder(Path!.Value);
    // … each app between this one and the holder is offered the request (default: passes)
    // NEW: run the holder's /system/access/HandleNoAccess in holder.actor.list.System.Context, handed the path, the
    // verbs and To = this app's key; its answer (a signed access, or its error) is this action's answer. Which
    // call door does it is the coder's (goal.call into another app's context has no door today).
}
```

The handler runs at the holder, in the holder's context. An inherited event would run in the asker's context and sign with the asker's key (`events.md:70`), so an inherited event can't be used here.

## Stage 6 — a value says who signed it (decision 28)

`PLang/app/data/this.cs:84` has `Signature`, read as `%x!signature…%`. `%x!signature.identity%` is already verified first and answers the key as text (`type/item/signature/this.cs:90-105`). **NEW**, beside it:

```csharp
/// <summary>Who signed this value, public only — <c>%x!Identity%</c>: the signature's identity, verified first (a
/// value that fails its verify answers the failure, never a name); none when the value is unsigned.</summary>
public async ValueTask<global::app.data.@this> Identity(global::app.actor.context.@this context) { … }
```

It is reached the way `!signature` is. Because it is an Identity object, `if %price!Identity% is %TrustedService%` compares by key (stage 1).
