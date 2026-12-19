# identity — expected code (for Ingi, never for the coder)

The code we're going to write, for Ingi to see before any of it exists. "Today" is the code as it is, quoted by file:line; **NEW** is new. Names and placement are proposals, and the coder owns the implementation. Decision numbers are the log's (`summary.md`).

Changes to the locked core, each Ingi's yes:
- `App(path)` on the app and its origin (4a).
- One birth method for `app` (3a, decision 50): the public constructor goes, and the one left takes the folder and the origin.
- A channel list is born over its parent's (3d, decision 51), and the origin answers the channels under a new app's actors.
- The module registry finds an action directly in `app.module` as module `app` (3c, decision 52).
- The one door takes its folder as a file path, and `file.Combine` declares the file it returns (3a, decision 53).
- `on.event` takes an `on.error` clause as its action, so an app-wide error event filters, recovers and retries as a step's own `on error` does (stage 5, decision 62).
- A NEW internal kind of path, the stores' (`path/file/store/this.cs`), which only plang's stores hold (4c, decision 71).
- `Verb` moves to path, `path.Verb` (4c, decision 72).

Nothing is added to `data`, `app`'s properties or the type system.

The stages run in the order 1, 2, 7, 3, 6, 4, 5. Stage 7 (decisions 70, 74–76) sits before stage 3 in this file.

## Stage 1 — the Identity answers for itself

Decisions 4, 5, 8, 24 and 35–45. Every variable, parameter and field in this stage is named for what it holds. The names that change from today are listed at the end.

### 1a. Identity compares itself, with an identity or a text (decisions 5, 35, 36, 37)

Today Identity has no `Order`, so the base answers by reference (`type/item/this.cs:179-180`). Every read of `%MyIdentity%` makes a new copy (`Public()`, `identity.cs:61-67`), so `%MyIdentity% == %MyIdentity%` is false. The builder already turns `if %Identity% is %MyIdentity%` into `==` (`os/system/modules/condition/if.notes.md:25`), and `==` asks the driving side's `Order` (`data/Operator.cs:226`). So the change is on the Identity.

`PLang/app/module/identity/type/identity.cs`, **NEW**:

```csharp
/// <summary>Just above text (as tag is, tag/this.cs:64), so an identity answers when it meets a text: the text is read
/// as its public key.</summary>
public override int Rank => 120;

/// <summary>The identity <paramref name="value"/> is: an identity as it is, a text read as its public key (the key's
/// setter makes a standard base64 key URL-safe, :27). Anything else is no identity.</summary>
public static Identity? Create(object? value, global::app.type.@this type) => value switch
{
    Identity identity => identity,
    global::app.type.item.text.@this text => new Identity(type) { PublicKey = text.Clr<string>() },
    _ => null,
};

/// <summary>The same identity when the public keys are, exactly: a key's case is part of it, so never the case-blind
/// text compare. The private key never takes part. An identity has no order, only same or not.</summary>
protected override ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this item,
    global::app.actor.context.@this context)
{
    if (Create(item, Type) is not { } identity) return new(global::app.data.Comparison.Incomparable);
    return new(string.Equals(PublicKey, identity.PublicKey, System.StringComparison.Ordinal)
        ? global::app.data.Comparison.Equal : global::app.data.Comparison.NotEqual);
}
```

`Made` (`identity.cs:56-57`) goes: `Order` is the one answer to "same key?".

### 1b. The app's identities are a list, and the list answers (decisions 38, 45, 47)

Today the identities are a `list<Identity>` in the identity setting (`identity/setting/this.cs:17`). Each one carries an `IsDefault` and an `IsArchived` flag (`identity.cs:37,40`), and every reader filters on them. Three members answer "did one of the app's identities sign this?", each by comparing key strings:
- the setting base's `IsOwn` (`type/item/setting/this.cs:130-141`);
- the identity setting's `IsOwn` (`identity/setting/this.cs:21-28`), which keeps archived ones in;
- resume (`snapshot/resume.cs:61-73`, below).

`PLang/app/module/snapshot/resume.cs:61-70` today:

```csharp
var (identities, missing) = Context.App.Code.Get<global::app.module.identity.code.IIdentity>();
if (identities == null) return Context.Error(missing!);
var signing = await identities.GetOrCreateDefaultAsync(new global::app.module.identity.Get(Context));
if (await signing.Value() is not { } current) return signing;
if (current.Made(signature)) return null;
var listed = await identities.ListAsync(new global::app.module.identity.list(Context));
if (await listed.Value() is not { } list) return listed;
if (list.Items().Any(identity => identity.Made(signature))) return null;
```

**The list, NEW** (the identity module's own type, beside `identity.cs`; its C# name is the coder's, because the `list` action holds `app.module.identity.list`):

```csharp
/// <summary>The app's identities in use. The first is the one the app signs as: a first run makes it, and `set default
/// identity` moves one to the front. Whether an identity is one of them is the list's own Contains
/// (type/item/list/this.cs:807), each comparing itself (1a). An archived identity is not in it: it is in Archived.</summary>
public sealed class list : global::app.type.item.list.@this<Identity>
{
    /// <summary>The archived identities: out of use, kept so `unarchive identity` can bring one back. A settings row
    /// one of them signed is still the app's; a snapshot one of them signed is not resumed (decisions 67, 68).</summary>
    [Store] public global::app.type.item.list.@this<Identity> Archived { get; }
    …
}
```

Its body holds the moves the identity actions make. Today `Default.cs` does them on a CLR `List` with the flags. `set default identity` moves one to the front. `archive identity` moves one from this list to its `Archived`, and `unarchive identity` moves it back: both inside the one type (68). The identity code's `List` hands the list whole, its archived ones with it, so a custom provider answers both through one member.

`PLang/app/module/identity/setting/this.cs` after:

```csharp
/// <summary>The identities in use, the one the app signs as first, and the archived ones (the list's Archived).</summary>
[Out, Store] public global::app.module.identity./* the list */ Identity { get; set; }
```

Its `IsOwn` is below, with the base's.

`IsDefault` and `IsArchived` go from `identity.cs` (:37, :40), from `Public()` and from the identity reader (`serializer/Reader.cs:29-30`). runtime2 has no release, so no stored row is moved.

**The identity code** (`IIdentity.cs`, `Default.cs`). `LoadAll`, `Current` and `GetOrCreateDefaultAsync` go. Two members answer instead:

```csharp
/// <summary>The app's identities in use. `list identities` answers it too.</summary>
Task<data.@this</* the list */>> List(global::app.actor.context.@this context);

/// <summary>The identity the app signs as: the first of its identities, made on a first run. It is made once: of two
/// first asks at once, the second finds what the first made (Change, Default.cs:362).</summary>
Task<data.@this<Identity>> Default(global::app.actor.context.@this context);
```

`list identities` answers the list itself, with no copies made without the key: a step holds the identities as it holds `%MyIdentity%`, and it can't reach a key (decision 44). So `Public()` goes.

**Resume** names the identity code as a slot, as the `list` action does (`list.cs:12-13`), and asks the list:

```csharp
[Code]
public partial global::app.module.identity.code.IIdentity Identity { get; }

// Refusal's last lines: the app's identities answer whether one of them signed it, each comparing itself (1a)
var identities = await Identity.List(Context);
if (await identities.Value() is not { } list) return identities;
if (await list.Contains(Context.Ok(signature.Identity))) return null;
return Context.Error(new global::app.error.@this(… "SnapshotNotTheApps", 403));   // as today, :71-73
```

`IsOwn` takes the identity, not the signature: a setting answers whether an identity is one of the app's, and the signature stays with its caller, the settings read that holds it (`actor/setting/this.cs:376`):

```csharp
// actor/setting/this.cs:376, the caller: the row's signature names who signed it
… && !await setting.IsOwn(signature.Identity, _context)

// type/item/setting/this.cs:130-141, the base: a row is the app's when the identity that signed it is one of the
// app's, in use or archived (67). The identity code is reached through the composed door, as the signature reaches
// verify (signature/this.cs:97-98): no Code.Get tuple. Its caller makes a setting and has no Data return
// (actor/setting/this.cs:366-382), so a list that can't be read is thrown whole
internal virtual async System.Threading.Tasks.ValueTask<bool> IsOwn(Identity identity, global::app.actor.context.@this context)
{
    var identities = await new global::app.goal.step.action.composed.@this(
        new global::app.module.identity.list(context), context).Start(context);
    if (await identities.Value</* the list */>() is not { } list) throw new global::app.error.AppException(identities.Error!);
    return await list.Contains(context.Ok(identity)) || await list.Archived.Contains(context.Ok(identity));
}

// identity/setting/this.cs:21-28, the identity setting: its own row is signed by a key it brings, so it asks the
// identities it holds, in use or archived (67)
internal override async System.Threading.Tasks.ValueTask<bool> IsOwn(Identity identity, global::app.actor.context.@this context)
    => await Identity.Contains(context.Ok(identity)) || await Identity.Archived.Contains(context.Ok(identity));
```

`signature.Identity` is an Identity from stage 6 on (decision 34).

Every other `IContext action` parameter in `IIdentity.cs` and `Default.cs` that reads only `.Context` becomes `global::app.actor.context.@this context` (decision 45). The members that take a real action (`Get(Get action)` with its `Name`, `Create(Create action)`, …) keep it. No member is named `…Async`.


### 1c. Each system variable is its own kind; the two identity ones are the actors' identities, with no fallback (decisions 8, 39, 48)

`PLang/app/type/item/variable/list/system.cs:15-29` today: a static array of (name, maker) pairs, found by its row number (`:45-52`, `:73-78`):

```csharp
private static readonly (string Name, System.Func<system, data.@this> Make)[] Table =
[
    ("Now", system => new data.DynamicData("Now", asker => asker.Ok(DateTimeOffset.Now), system._context, system.Datetime)),
    ("NowUtc", system => new data.DynamicData("NowUtc", asker => asker.Ok(DateTimeOffset.UtcNow), system._context, system.Datetime)),
    ("GUID", system => new data.DynamicData("GUID", asker => asker.Ok(Guid.NewGuid()), system._context,
        system._context.App.type.list[typeof(global::app.type.item.guid.@this)])),
    // the app's own identity, without its private key
    ("MyIdentity", system => new data.DynamicData("MyIdentity", asker => asker.Ok(asker.Actor.DefaultIdentity?.Public()), system._context)),
    // who the asking actor acts for: its identity's public key, else, in a local run, the app's own
    ("Identity", system => new data.DynamicData("Identity",
        asker => asker.Ok((asker.Actor.Identity ?? asker.Actor.DefaultIdentity)?.PublicKey), system._context)),
    ("!app", system => new data.DynamicData("!app", asker => asker.Ok(system._context.App), system._context)),
    ("!context", system => new data.DynamicData("!context", asker => asker.Ok(system._memory.Context), system._context)),
];
```

After, a folder `variable/list/system/`, with a file per variable (`obp-smells.md`, "folder per concept, file per variant"). There is no static, no table and no row number. Each variable's value is in its own class, handed to `DynamicData`'s constructor as it is today (`data/this.cs:964`), so nothing is added to `data`.

`variable/list/system/now.cs`, `nowutc.cs`, `guid.cs`, `myidentity.cs`, `identity.cs`, and the two for `!app` and `!context`, **NEW** (the last two class names are the coder's, since `app` and `context` would shadow names in scope):

```csharp
// a system variable is its own kind: its value is worked out each time it is read, in the reader's context
internal sealed class now(global::app.type.item.variable.list.@this memory)
    : data.DynamicData("Now", context => context.Ok(DateTimeOffset.Now), memory.Context,
        memory.Context.App.type.list[typeof(global::app.type.item.datetime.@this)]);

internal sealed class nowutc(global::app.type.item.variable.list.@this memory)
    : data.DynamicData("NowUtc", context => context.Ok(DateTimeOffset.UtcNow), memory.Context,
        memory.Context.App.type.list[typeof(global::app.type.item.datetime.@this)]);

internal sealed class guid(global::app.type.item.variable.list.@this memory)
    : data.DynamicData("GUID", context => context.Ok(Guid.NewGuid()), memory.Context,
        memory.Context.App.type.list[typeof(global::app.type.item.guid.@this)]);

// the app's identity: the System's, the one selected, whoever selected it
internal sealed class myidentity(global::app.type.item.variable.list.@this memory)
    : data.DynamicData("MyIdentity", context => context.Ok(context.App.actor.list.System.Identity), memory.Context);

// who the reading actor acts for; none when nobody signed. Never the app's by default
internal sealed class identity(global::app.type.item.variable.list.@this memory)
    : data.DynamicData("Identity", context => context.Ok(context.Actor.Identity), memory.Context);

// the app and the context this memory is, as the app's shortcuts (/system/shortcut/) read their reader's place
… ("!app", context => context.Ok(memory.Context.App), memory.Context)
… ("!context", context => context.Ok(memory.Context), memory.Context)
```

`variable/list/system/this.cs`, the system variables under a memory, in place of `system.cs`:

```csharp
/// <summary>The system's variables under a memory: what a name the memory holds nothing for reads last. Each is made
/// the first time it is asked for, and its value is worked out on each read. A name set in the memory shadows its
/// system variable.</summary>
internal sealed class @this(global::app.type.item.variable.list.@this memory)
{
    internal data.@this Now => _now ??= new now(memory);
    internal data.@this NowUtc => _nowutc ??= new nowutc(memory);
    internal data.@this GUID => _guid ??= new guid(memory);
    internal data.@this MyIdentity => _myidentity ??= new myidentity(memory);
    internal data.@this Identity => _identity ??= new identity(memory);
    // … !app and !context the same way
    private data.@this? _now, _nowutc, _guid, _myidentity, _identity;

    /// <summary>The system variable <paramref name="name"/> names, whatever its case, made on this ask; null for any
    /// other name. It compares the name with each variable's without making the others.</summary>
    internal data.@this? this[string name] => …;

    /// <summary>Every system variable, in the order they are read, each made as it is reached.</summary>
    internal IEnumerable<data.@this> All { get { yield return Now; yield return NowUtc; … } }
}
```

`Contains(name)` goes, because `this[name] is not null` answers it. `Names` goes too: a variable's name is its own (`All`). The variable list (`variable/list/this.cs:66, 306, 352, 378, 406`) asks the same through these members.

`%MyIdentity%` is the System's own object, private key included (decision 40), but a step can't read or use the key (decision 44):
- plang reaches only `[LlmBuilder]` members (`type/list/this.cs:362-387`), and `PrivateKey` isn't one;
- every view a step writes through drops or masks `[Sensitive]`.

### 1d. An actor holds its identity; the System's loads itself (decisions 39, 41, 42)

`PLang/app/actor/this.cs:121-125` and `:157-171` today:

```csharp
/// This actor's own identity. The system's is held by the identity store as the app's default once it is
/// resolved (<c>%MyIdentity%</c>); a user's or a service's is set by the HTTP/signing layer.
public Identity? Identity { get; set; }

internal Identity? DefaultIdentity
{
    get
    {
        var (provider, _) = App.Code.Get<IIdentity>();
        if (provider == null) return null;
        // sync over async: a computed value answers synchronously on read
        var result = provider.GetOrCreateDefaultAsync(new global::app.module.identity.Get(App.actor.list.System.Context)).GetAwaiter().GetResult();
        return result.Success
            ? (result.Peek() as global::app.type.item.@this)?.Clr<Identity>() ?? result.Peek() as Identity
            : null;
    }
}
```

After. `DefaultIdentity` goes:

```csharp
/// <summary>Who this actor acts for. Whoever starts the run sets it: the local start the System's, a request the
/// identity that signed it (or none), a schedule the identity of whoever set it up. Until one is set, the actor's role
/// answers: the System's is the app's selected identity, made on the first ask and loading itself on its first use; a
/// User's is none, never the app's.</summary>
public Identity? Identity
{
    get => _identity ??= Role.Identity(App);
    set => _identity = value;
}
private Identity? _identity;
```

`role/this.cs`, `role/system.cs` and `role/user.cs`, **NEW**, each role answering for itself:

```csharp
// role/this.cs
internal abstract Identity? Identity(global::app.@this app);
// role/system.cs: the app's selected identity, not loaded yet
internal override Identity? Identity(global::app.@this app) => new(app.type.list[typeof(Identity)]);
// role/user.cs: nobody, until a start sets one
internal override Identity? Identity(global::app.@this app) => null;
```

"Who is this app?" has one answer, the identity code's `Default` (1b), read from the app's own identity rows (decision 81). The System's role answers the app's identity **by pointer**, the identity module's own NEW type: born holding the app's identity type, so plang reads it as an identity; it holds nothing and never becomes an identity. Each door it is used through asks the identity code, in the asker's app, and answers through the identity it gets:

```csharp
// actor/this.cs and the roles: who an actor acts for is an item of the identity type, the app's pointer or an
// identity, so no C# reads an identity's facts off a pointer (nothing in production reads them off an actor today:
// only %Identity% and the start's copy read it)
public global::app.type.item.@this? Identity { get => _identity ??= Role.Identity(this); set => _identity = value; }

// role/system.cs: the app's identity, by pointer (81)
internal override global::app.type.item.@this Identity(global::app.actor.@this actor)
    => new /* pointer */(actor.App.type.list[typeof(Identity)]);

// the pointer, NEW: no field; each door asks the one answer
//   Value(data)        → await code.Default(data.Context.App.actor.list.System.Context), the identity, whole
//   Get(parent, key)   → that identity's Get
//   Write(writer)      → that identity's Output
//   Order(item, ctx)   → that identity's compare; it ranks above Identity's 120, so with a pointer on either side of `is` it drives

// type/item/computed.cs: a computed answers what its answer answers (today it stops at the pointer)
public override async ValueTask<@this> Value(global::app.data.@this data) => await Compute(data.Context).Value(data);
```

An Identity is always a real one, made from its members (a stored row, a text read as a key, a request's signer, a first run's make). Nothing loads it and nothing makes it "selected": `_selected`, `_load`, `Load`, `From`, `Take` and `Fact` go.

The private key is the Identity's own member again, saved with it (decision 83). Stage 1 had moved it to a row of its own (69), because the Store view writes `[Sensitive]` members (`View.cs:192-195`) and a signature holding the Identity (66) would have written it into every signed row. That is met where it arises: a signature points at its signer by public key (stage 6), never writing the identity whole. So the identity row holds each identity with its key, making one is one save signed by itself (82), and the key setting, `Keep`, the key-row lookup and the loader `Key(context)` go:

```csharp
// identity.cs: its private key, saved with it in the identity row; a step never reaches it (not [LlmBuilder], 44)
[Store, Sensitive] … /* name to come: not Key, which is what finds the identity */
```

The local start (stage 3's `app.start`) sets `user.Identity = system.Identity`: both actors hold the pointer. When the selection changes (`set default identity`, a new default, the default renamed), nothing is dropped: the next use of the pointer asks the code and gets the new one, so `%Identity% is %MyIdentity%` stays true on a local run, and a variable set from `%MyIdentity%` follows too. A signature keeps the identity that signed it (66): the signer was handed the real one.

The first identity is the default (decision 78): `create identity alice` on a fresh app makes alice the one the app signs as, holding her key before her row is saved, as a first run's identity does (42). No 'default' is made beside her.

The identity row signs itself (decision 82). A setting answers who signs its row, beside `IsOwn`, and the settings' `Save` signs with that answer before it stores the row, so the wire finds it signed and leaves it:

```csharp
// type/item/setting/this.cs, NEW: who signs a row of this setting; the app's identity, from the identity code
internal virtual async ValueTask<data.@this<Identity>> Signer(global::app.actor.context.@this context) { … code.Default(…) … }

// identity/setting/this.cs, NEW: its own first identity, on the copy being saved; a first run's holds its key from its make
internal override async ValueTask<data.@this<Identity>> Signer(global::app.actor.context.@this context) { … Identity's first … }

// actor/setting/this.cs, Save: the row is signed by the one its setting names, in the view the store writes, before it is stored
```

The identity code changes its own copy of the setting, never the one `Get` serves: the two lists copied too (`Build` shares a list option, `actor/setting/this.cs:395`), and a rename makes a renamed Identity. A failed save leaves memory as it was, and its error is the answer, whole. The handoff `System.Identity = identity` (`Default.cs:341,345`, read at `origin/code.cs:67`) goes (stage 2).

### 1e. The signer is handed the identity (decision 40)

`PLang/app/module/signing/sign.cs:31` and `signing/code/Ed25519.cs:22-30` today:

```csharp
public async Task<data.@this> Start() => await Signer.SignAsync(this);

public virtual async Task<data.@this> SignAsync(sign action)
{
    // The app's identity, its key whole, from its owner (the identity setting) — never through identity.get, which
    // hands a step the identity without its key
    var (provider, missing) = action.Context.App.Code.Get<global::app.module.identity.code.IIdentity>();
    if (provider == null) return action.Context.Error(missing!);
    var identityResult = await provider.GetOrCreateDefaultAsync(new identity.Get(action.Context));
    if (!identityResult.Success) return identityResult;
    var identity = (Identity)(await identityResult.Value())!;
    …
```

After:

```csharp
// sign.cs: the app's identity signs (decision 24), the one the identity code answers, handed whole (81); the same in
// this.Snapshot.cs:31 and wire/kind/plang/this.cs:46
public async Task<data.@this> Start()
    => await (await Identity.Default(Context.App.actor.list.System.Context)).Use(identity => Signer.Sign(this, identity));

// ISigning and Ed25519: signs with the identity it is handed; it never asks where a key is kept. VerifyAsync is Verify
// too. The two crypto primitives ISigning also declares, Sign(unsigned, privateKey) and Verify(signature), are called
// only inside Ed25519 (:69, :123), so they leave the interface and are Ed25519's own
public virtual async Task<data.@this> Sign(sign action, Identity identity)
{
    …   // :32-64 as today: the data settled, its hash, the unsigned signature, the identity on it whole (stage 6)
    // the key is the identity's own member (83); an identity holding none (someone else's) is the answer, named
    …   // signs with the identity's private key member
    // … :66-75's catch as today: the primitive throws, and its error is the answer
}
```

### Names that change

| where | today | after | why |
|---|---|---|---|
| `identity.cs`, `Order` | `other` | `item` | the base types it `item`: whatever meets the identity (37) |
| `identity.cs`, `Create` | `raw` | `value` | a value of any kind |
| `variable/list/system.cs` | `asker` | `context` | the reader's context (39) |
| `variable/list/system.cs` | `Table`, `Row`, `_made`, `Contains`, `Names` | a class per variable, a member each, `this[name]`, `All` | no static, no table (48) |
| `snapshot/resume.cs` | `identities`, `missing` | the slot `Identity` | the identity code, a `[Code]` slot as in the `list` action |
| `snapshot/resume.cs` | `signing`, `current`, `listed` | `identities`, `list` | the identity code's answer, and the list it holds (47) |
| `IIdentity.cs`, `Default.cs` | `LoadAll`, `Current`, `GetOrCreateDefaultAsync` | `List`, `Default` | nouns for what they answer; the list holds the identities (47) |
| `IIdentity.cs`, `Default.cs` | `GetAsync`, `CreateAsync`, … `ListAsync`, `ExportAsync` | `Get`, `Create`, … `List`, `Export` | no `Async` in a name |
| `IIdentity.cs`, `Default.cs` | `IContext action` | `context` | they read only `.Context` (45) |
| `identity.cs` | `IsDefault`, `IsArchived` | gone | the default is the list's first, an archived one is in `Archived` (47) |
| `ISigning.cs`, `Ed25519.cs` | `SignAsync`, `VerifyAsync` | `Sign`, `Verify` | no `Async` in a name |
| `signing/code/Ed25519.cs` | `provider`, `missing`, `identityResult` | gone | the identity is handed in (40) |

## Stage 2 — each app's key is in its folder's store (decision 25)

Today the store's `Current` (`identity/code/Default.cs:379-388`) answers the stored default. When there is none, it answers `origin.Identity(app)`:
- the code origin answers `System.Identity`, the handoff the store itself set (`origin/code.cs:67`);
- an actor origin answers `Identity ?? DefaultIdentity` (`actor/this.cs:234`). That is the parent actor's identity, whatever folder the sub app sits in.

After, there is one answer: the identity code's `Default` (1b), read from the store in the `.data` of the folder the app sits on.
- `origin.Identity` goes from the origin interface, from `origin/code.cs:67` and from `actor/this.cs:234`.
- The handoff goes too (`Default.cs:341,345`). On a first run the System's identity makes its key and holds it before its row is saved (1d), so nothing has to be handed over.
- `Current` goes with `LoadAll` (47).

A sub app on its parent's folder opens the same file (`actor/setting/this.cs:61`), so it already has its parent's key. Nothing changes for it (decision 49).

## Stage 7 — an app owns the kinds and actions it adds (decisions 70, 74, 75, 76)

Every app's type list and module registry are layers over its origin's (`type/list/this.cs:32-40`, `app/this.cs:365`). Today a kind or an action added to something below the layer goes to the origin: the code writes it onto its own type or module (`origin/code.cs:69-75`), an actor refuses (`actor/this.cs:236-244`). After, every app, the root included (75), holds what it adds in its own layer of the element, made by the first thing it adds there. Nothing below is written, and nothing is made for an app that adds nothing.

### 7a. The type list: a kind is born holding the list's own type

`type/list/Registry.cs:301-304` today (and the same at `:319`, `:324`, `:329`, `:350`: each kind `Enlist` makes is born holding the type as `Named` finds it, here or below):

```csharp
foreach (var (clr, type) in library.Kind)
    if (Named(type) is { } owner
        && Hold((global::app.type.kind.@this)System.Activator.CreateInstance(clr, owner)!) is { } refused)
        return refused;
```

After: born holding this list's own type of that name, so holding it never writes below:

```csharp
foreach (var (clr, type) in library.Kind)
    if (Named(type) is { } named)
        Put((global::app.type.kind.@this)System.Activator.CreateInstance(clr, Own(named))!);

// NEW: this list's own type for `type`: itself when this list holds it, else its layer, made on this first ask and
// held in this list's rows, so Named and Classed find it before the one under (their own maps first, :69, :87)
private global::app.type.@this Own(global::app.type.@this type)
{
    if (ReferenceEquals(type.Types, this)) return type;
    lock (_lock)
    {
        if (_named.GetValueOrDefault(type.Name) is { } own) return own;
        var layer = new global::app.type.@this(type.Name, type.ClrType!, this, under: type);
        base.Add(layer);
        return layer;
    }
}
```

`Hold` (`:241-246`), `Holds` (`:250`) and the list's `_origin` (`type/list/this.cs:43`, asked only by them) go; `Add(kinds)` (`:227-238`) guards the formats, then puts each. A kind of the same name the app adds replaces the one below only in its own layer.

The type's list birth (`type/this.cs:856`) takes **NEW** `under`: the layer's name, class and facts are the one under's; its empty kind is born over the one under's (`kind/empty/this.cs:62`, **NEW** `under`), and answers from its own kinds first, then the one under's: `this[name]` (`:115`), `Kinds` (`:110`), `Coin` (`:137`), and its format members (`Mime`, `Extension`, `Encode`, `Decode`).

A walk of the list sees a layer in place of the type it lies over: `Find(key)` (`type/list/this.cs:75-87`) would otherwise meet `text` twice and throw. "The same type" needs nothing: a type is equal by `{Name, Kind, Strict}` (`type/this.cs:629-633`), so the layer equals the type it lies over.

### 7b. The module registry: an action goes into the registry's own module

`module/this.cs:126-141` today:

```csharp
public void Register(string module, string actionName, System.Type type)
{
    var owner = Of(module);
    if (owner[actionName]?.Class == type) return;
    owner.Root.Register(owner, actionName, type, Root);
}
private void Register(@this module, string action, System.Type type, @this asker)
{
    if (!ReferenceEquals(this, asker)) asker.App.origin.Register(module, action, type);
    else module.Add(action, type);
}
```

After: `Of` answers this registry's own module, so the action goes into it:

```csharp
public void Register(string module, string actionName, System.Type type)
{
    var owner = Of(module);
    // the same action again is the same answer, whichever layer holds it
    if (owner[actionName]?.Class == type) return;
    owner.Add(actionName, type);
}

// The registry's own module of the name: its own when it holds one, else a module made now over the one below (or
// over none), listed here so Named finds it first — under the lock, so parallel registrations reach one module
private @this Of(string name)
{
    lock (Root._registering!)
    {
        if (Own(name) is { } own) return own;
        var born = new @this(name, Root, under: Named(name));
        list.Add(born);
        System.Threading.Interlocked.Increment(ref Root._own);
        return born;
    }
}
```

`Own(name)` is **NEW**: this registry's own module of the name, never one below. `Named` (`:121-122`) answers this registry's own module first, then the one under's. The module's birth (`:85-90`) takes **NEW** `under`; its actions answer from its own first, then the one under's: `this[actionName]` (`:235-236`), `Action` (`:230-231`), and `Has` (`:222`), so an event bound on `file` runs for the layer's actions too. The private `Register(module, action, type, asker)` goes. `Remove` stays as it is: taking out its own layer drops only the layer, and the module below shows again; taking out a module below is still refused for a sub app (`ModuleShared`).

### 7c. The origin

`Hold` and `Register` leave the origin interface (`origin/this.cs:61-67`), with `origin/code.cs:69-75` and `actor/this.cs:236-244` (75). `Remove` stays.

### What it costs (76)

An app that adds nothing makes no layer and copies nothing; a lookup misses its own empty map once, then reads the one under, as today. An app that loads a DLL makes one layer per type and module the DLL touches, and they go with the app. It then holds code of its own (`app.HasCode`, `app/this.cs:66`), so it reads its own goals: the goals its maker read were bound to the maker's types and modules (`actor/this.cs:228-232`). The DLL stays in the process (`Assembly.LoadFrom`, `file/this.Operations.cs:34`, answers the same assembly for the same path); unloading it is backlog item "Sub apps own their code" (b).

## Stage 3 — the root app and `app.start` (decisions 14, 21, 31)

### 3a. One birth method; a root's stores are where its maker says (decisions 21, 50)

Today `app` has two constructors, one per origin (`app/this.cs:319-322`, `:326`):

```csharp
// a root app, made by C# (the CLI, a test): its origin is the code
public @this(string absolutePath, string? environment = null, Wiring wiring = Wiring.console)
    : this(absolutePath, new global::app.origin.code(wiring), environment) { }
// a sub app, made by a running app (snapshot resume, the test runner): its origin is the actor
internal @this(string absolutePath, global::app.actor.@this actor) : this(absolutePath, actor, null) { }
```

Every app's stores are in `<folder>/.data` (`filesystem/this.cs:22`). The root app at the OS root (decisions 14, 31) can't write `/.data`; its stores, the root key among them, are in the user's app data folder (decision 21). Only its maker, the Executor, knows that.

After, one birth method for every app (pattern 10): its folder and its origin. It is today's private one (`:328`), made `internal` (the origin is internal; nothing outside PLang makes an app). `environment` goes with the public one: no caller passes it, and it is the app's setting (`%!app.setting.environment%`), given as any setting is.

The folder is a path, passed on whole (decision 53): the app hands it to its origin, the origin to the disk, and the disk, the one place a path meets `System.IO`, is the only one that uses it. No caller reads `.Absolute` to make an app.

```csharp
// app/this.cs: the one door
internal @this(global::app.type.item.path.file.@this folder, global::app.origin.@this origin) { … }

// origin/this.cs: the origin makes the app's disk from its folder
global::app.type.item.path.file.filesystem.@this Filesystem(global::app.type.item.path.file.@this folder);

// origin/code.cs: a root app, made by C#: its stores are where its maker says
internal code(Wiring wiring, global::app.type.item.path.file.@this store) { … }
public filesystem.@this Filesystem(global::app.type.item.path.file.@this folder) => new(folder, _store);

// actor/this.cs:184-196, a sub app's origin: the folder answers whether it is in its maker's (path.IsUnder,
// path/this.cs:169); its stores are in its own folder's .data, as today
global::app.type.item.path.file.filesystem.@this global::app.origin.@this.Filesystem(global::app.type.item.path.file.@this folder)
{
    if (!folder.IsUnder(App.filesystem.root).Value) throw new global::app.error.AppException(/* OutsideItsMaker, as today */);
    if (folder.IsUnder(App.filesystem.store).Value) throw new global::app.error.AppException(/* OutsideItsMaker, as today */);
    return new(folder, folder.Combine(global::app.store.@this.Folder));
}

// filesystem/this.cs:18-23: born of its folders; each folder answers where the OS lands for it, on the first ask
// (decision 54). Land (:41-45), the disk's copy of the path's own answer, goes
public @this(global::app.type.item.path.file.@this folder, global::app.type.item.path.file.@this store)
{
    _root = new(() => folder.Location(this) ?? folder);   // a link loop: the folder as written, as today
    _store = new(() => store.Location(this) ?? store);
    // the runtime's os folder: a path made from the runtime's folder, which .NET answers (the perimeter), with the
    // folder's own type; the path joins "os" and answers its location, as the others do
    _os = new(() =>
    {
        var os = new global::app.type.item.path.file.@this(AppContext.BaseDirectory, folder.Type).Combine("os");
        return os.Location(this) ?? os;
    });
}

// path/file/this.cs:63: the body as today; it declares the file path it returns, so the disk needs no cast
internal override global::app.type.item.path.file.@this? Location(global::app.type.item.path.file.filesystem.@this filesystem)
    => Landing(filesystem, last: true) is { } landing ? filesystem.Long(landing) : null;
```

`file.Combine` (`path/file/this.Derivation.cs:38`) answers a file, which it already makes; its declared return becomes `file.@this` (C#'s covariant return, NEW). `Location` is internal, so its narrower return is no change to path's public surface.

The callers say what they mean:

```csharp
// Executor, the perimeter: the command line's folder and the OS's app data folder (%LocalAppData% on Windows,
// ~/.local/share on Linux, ~/Library/Application Support on macOS) become paths here, once, with the type the disk
// gives its own folders today (filesystem/this.cs:43); there is no app yet to make them
var type = new global::app.type.@this("path", typeof(global::app.type.item.path.file.@this), "file");
var root = new global::app.@this(new global::app.type.item.path.file.@this("/", type),
    new global::app.origin.code(global::app.Wiring.none, new global::app.type.item.path.file.@this(/* <app data>/plang */, type)));

// snapshot resume, the test runner: a sub app on the app's own folder, the path as it is
new global::app.@this(context.App.filesystem.root, context.Actor);
```

**Tests, through one wrapper.** No test makes a path to make an app. `PLang.Tests/Shared/Parent.cs` gains the door the ~1,200 sub-app calls go through (`new app("/app", Parent.Actor)` becomes `Parent.App("/app")`), and the ~500 own-root calls go through one helper beside it; the coder names both:

```csharp
// PLang.Tests/Shared/Parent.cs: a test's app, a sub app of the test process's root, at a folder under its root
public static global::app.@this App(string folder) => new(_app.Value.filesystem.root.Combine(folder), Actor);

// a test's own root app; its stores are in its folder's .data, as every app's are
public static global::app.@this Root(string folder, global::app.Wiring wiring = global::app.Wiring.console)
{
    var at = new global::app.type.item.path.file.@this(folder, new global::app.type.@this("path", typeof(global::app.type.item.path.file.@this), "file"));
    return new(at, new global::app.origin.code(wiring, at.Combine(global::app.store.@this.Folder)));
}
```

### 3b. Executor (`PLang/Executor.cs:42-44`)

Today:

```csharp
var app = new global::app.@this(startupDirectory, wiring: global::app.Wiring.none);
global::app.@this.WireDefaultConsoleChannels(app.actor.list.System);
global::app.@this.WireDefaultConsoleChannels(app.actor.list.User);
```

After:

```csharp
// the machine's root app first (decision 14), at the OS root, its stores in app data (3a)
var root = new global::app.@this(/* the folder / and the stores' folder as paths, as 3a shows */);
var context = root.actor.list.System.Context;
// the requested app is started by the root through the one door, the step a plangOS daemon runs (3c). The command line
// is parsed here, at the perimeter, as today; its settings and variables ride in as the action's parameters
return await new global::app.goal.step.action.composed.@this(
    new global::app.module.start(context) { Path = …, Goal = …, Setting = …, Variable = … }, context).Start(context);
```

### 3c. The app's own action, `app.start` (`PLang/app/module/start.cs`, **NEW**, decision 52)

A step that runs another app (`- run app '/myapp', goal=Start, name="Ingi"`) is the app's own action, `app.start` in plang. Its C# can't sit in a module folder named `app`: a namespace `app.module.app` would hide the root `app` inside every module (each writes `app.type…` unqualified, e.g. `module/list/last.cs:8`). So it sits directly in `app.module`, beside the registry, and the registry gains one rule (`module/this.cs:153-154`, locked core, Ingi's yes):

```csharp
// today: the module is the namespace segment after app.module; an action directly in app.module is skipped
if (type.Namespace == null || !type.Namespace.StartsWith(baseNamespace + ".")) continue;
Register(type.Namespace[(baseNamespace.Length + 1)..], attr.Name ?? type.Name.ToLowerInvariant(), type);
// after: an action directly in app.module is the app's own, module "app"
```

Its teaching is `os/system/modules/app/{module,start}.{description,notes,examples}.md`, so the builder maps "run app …" and "start app …" to it.

```csharp
/// <summary>Starts the app in Path as a sub app of the app the step runs in, with the command line's settings and
/// variables, and runs its goal. It is the local start: the app's User acts for the app's own identity (decisions 4,
/// 41). In plangOS the daemon's goal is this step.</summary>
[Action("start")]
public partial class start : IContext
{
    /// <summary>The app's folder: under the app the step runs in (actor/this.cs:184-196 refuses anything else).</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.path.file.@this> Path { get; init; }   // an app's folder is on a disk
    public partial data.@this<global::app.goal.@this>? Goal { get; init; }   // as goal.call's Name (module/goal/call.cs:18)
    public partial data.@this<global::app.type.item.dict.@this>? Setting { get; init; }
    public partial data.@this<global::app.type.item.dict.@this>? Variable { get; init; }

    public async Task<data.@this> Start()
    {
        // the path is opened where the app is made from it; one that didn't resolve is the answer as it is
        return await Path.Use(async path =>
        {
            // the one door (3a), the path whole, with this app's System as the parent; its origin judges the folder
            var app = new global::app.@this(path, Context.App.actor.list.System);
            // the local start: the User acts for the app's identity, the System's own object; nothing is loaded here (1d)
            app.actor.list.User.Identity = app.actor.list.System.Identity;
            // … Goal, Setting and Variable set on it, as Executor.Configure sets them today; then it runs (app/this.cs:492)
            return await app.Start();
        });
    }
}
```

### 3d. A sub app's channels are a layer over its parent's (decision 51)

Today a sub app's input is always EOF (`actor/this.cs:198-200`, `Console => true`, so `actor/this.cs:151` makes its channel list with the console's channels and an EOF input). After 3b the requested app is a sub app of the root, so `ask user` could not read what the user types; the root holds the terminal, and nothing asks the root.

After, a sub app's actors take their parent actor's channels, as its types, modules and goals are layers over its parent's:

```csharp
// origin, NEW member: the channels a new app's actors are layered over. An actor answers its own; the code (a root)
// answers none, and wires its own as today
global::app.channel.list.@this? Channel { get; }

// actor/this.cs:151: an actor's channels, over its app's origin's
_channels = new global::app.channel.list.@this(app, this, console, app.origin.Channel);

// actor/this.cs:200: a sub app makes no console channels of its own: its parent's are under it
bool global::app.origin.@this.Console => false;

// channel/list/this.cs:95: born over its parent's (NEW parameter)
internal @this(app.@this app, global::app.actor.@this? actor, bool console, @this? parent) { … _parent = parent; }

// channel/list/this.cs:143: a name it doesn't hold is its parent's; this[name] and Verify read the same way. What it
// registers is its own (Register, Set), never written onto its parent's
public channel.@this? Get(string name)
    => Rows.TryGetValue(name, out var channel) && channel.Available ? channel : _parent?.Get(name);
```

So the app started under the CLI's root writes to and reads from the user's terminal, and a test's sub app reads the test's EOF input. A write by a sub app on its parent's channel is that channel's, so the parent's channel events see it, in the parent's context, as the parent sees its own output. The channel list is locked core, and this change is Ingi's yes.

## Stage 4 — access by the app tree (decisions 9, 16–20)

### 4a. The app a path is in (`app/this.cs` and the origin interface, **NEW**, the one core addition: Ingi's yes)

```csharp
/// <summary>The app <paramref name="path"/> is in: this one when it is in its folder (.data included), else the app
/// its origin answers, up to the root, which answers for whatever reaches it. Each app answers for its own folder, the
/// nearest first (decision 18).</summary>
internal global::app.@this App(global::app.type.item.path.@this path)
    => path.IsUnder(filesystem.root).Value ? this : origin.App(path, this);
```

`origin.App(path, app)`: an actor origin answers `App.App(path)`, which is its own app asked the same. The code origin answers `app`, the root itself, so there is no null.

### 4b. The access (`PLang/app/module/access/type/access.cs`, **NEW**: the access module's type)

```csharp
/// <summary>Access to a path, given to one app. The signature on the Data that carries it says who gave it and until
/// when; the access says to whom, where and what. It replaces today's grant (type/item/permission/this.cs), whose
/// Actor goes with the per-actor grants.</summary>
[PlangType("access")]
public abstract class @this : global::app.type.item.@this   // PLang/app/module/access/type/access/this.cs
{
    /// <summary>The app it is for, public key only: only that app can use it (decision 17).</summary>
    [Out, Store] public Identity Identity { get; }
    /// <summary>Where; how a path is matched is the access's kind (exact, glob).</summary>
    [Out, Store] public global::app.type.item.path.@this Path { get; }
    [Out, Store] public IReadOnlySet<Verb> Verbs { get; }
    /// <summary>For the run only, never saved ("give access … for session").</summary>
    [Out, Store] public bool Session { get; }

    /// <summary>Whether it lets <paramref name="identity"/> <paramref name="verb"/> <paramref name="path"/>, by its own
    /// facts. Who signed it and until when are its signature's.</summary>
    internal async ValueTask<bool> Allows(Identity identity, global::app.type.item.path.@this path, Verb verb,
        global::app.actor.context.@this context)
        => Verbs.Contains(verb) && await Covers(path, context)
           && await Identity.Compare(identity, context) == global::app.data.Comparison.Equal;

    // whether its Path covers this path: each kind answers
    private protected abstract ValueTask<bool> Covers(global::app.type.item.path.@this path, global::app.actor.context.@this context);
}

// access/type/access/exact.cs: its Path itself, compared as paths compare (item.Compare, item/this.cs:166)
private protected override async ValueTask<bool> Covers(global::app.type.item.path.@this path, global::app.actor.context.@this context)
    => await Path.Compare(path, context) == global::app.data.Comparison.Equal;

// access/type/access/glob.cs: the paths its pattern matches; the glob is born once with it (path/Glob.cs)
private protected override ValueTask<bool> Covers(global::app.type.item.path.@this path, global::app.actor.context.@this context)
    => new(_glob.Matches(path));
```

The match is a kind of access, decided at its birth (decision 58): a path with a wildcard (`/data/**`) is a glob, any other is exact. It replaces today's `Match` choice and its switch (`permission/this.cs:101`). `Glob.Matches` (`path/Glob.cs:14`) gains an overload that takes the path; the string is read inside the path's own code.

An app's accesses are an access list type (decision 57), held by the access setting as the identities are (47): a row in its System's settings, read on its first ask. A session access is never saved, and the coder picks its layer. The list answers; the provider and the gate (4c, `access.check`) pass its answer on whole.

```csharp
// PLang/app/module/access/type/list.cs, NEW: an app's accesses
public sealed class list : global::app.type.item.list.@this<access>
{
    /// <summary>Ok when one of these accesses lets this app <paramref name="verb"/> <paramref name="path"/>, signed by
    /// the app the path is in and not past its expiry; else PermissionDenied (decision 16).</summary>
    internal async Task<data.@this> Check(global::app.type.item.path.@this path, Verb verb, global::app.actor.context.@this context)
    {
        // this app's identity, its System's, loaded on its first use (1d); and the app the path is in (4a)
        var identity = context.App.actor.list.System.Identity!;
        var app = context.App.App(path);
        // each element is a Data<access> (list/this.cs:307): the access says to whom, where and what; its signature who
        // gave it and until when. Both are used here, so both are opened here
        foreach (var data in Items(context))
        {
            if (data.Signature is not { } signature || await data.Value() is not { } access) continue;
            if (await access.Allows(identity, path, verb, context)
                && !(await signature.Expired(context)).Value
                && await app.actor.list.System.Identity!.Compare(signature.Identity, context) == global::app.data.Comparison.Equal)
                return context.Ok();
        }
        return context.Error(new global::app.error.PermissionDenied(path, verb));
    }
}

// the access module's provider (IAccess): each carrier is opened where its value is used, and keeps its name once
// opened (a lambda's parameter may hide the outer one, C# 8+); a failed one is the answer as it is
public async Task<data.@this> Check(data.@this<global::app.type.item.path.@this> path, data.@this</* the verb */> verb,
    global::app.actor.context.@this context)
{
    var list = await List(context);
    return await path.Use(path => verb.Use(verb => list.Use(list => list.Check(path, verb, context))));
}
```

`signature.Identity` is an `Identity` here, which stage 6 makes it; so stage 6 runs before this stage (decision 57).

The signature's bytes are verified when the row is read, as a stored grant's are today (`filesystem-permission.md`, "Grant verification").

### 4c. The gate (`path/this.Authorize.cs:36-48`, `:67-81`)

Today the gate runs `Standing` (in root, the stores refusal, `Permission.Find`), then `named && AskedByOs`, then `actor.Permission.Ask(…y/n/a…)` and `Keep`.

After:

```csharp
private protected async Task<data.@this> Authorize(Verb verb, @this path, actor.context.@this context, bool named = false)
{
    // its own folder but not its stores, whatever the actor; what ships with plang, read and run (decisions 9, 19, 32,
    // 71); a store's own file answers for itself
    if (path.Standing(verb, context.Filesystem)) return context.Ok();
    // what ships with plang naming its own path: trusted, as today (:44); left as it is (decision 56)
    if (named && AskedByOs(context)) return context.Ok();
    // the access module answers, through the composed door signature uses for verify (signature/this.cs:97-98): an
    // access this app was given by the app the path is in, or PermissionDenied; its answer is the gate's, whole (decision 55).
    // Nobody is asked: a PermissionDenied goes to whoever handles it (decision 10)
    return await new global::app.goal.step.action.composed.@this(
        new global::app.module.access.check(context) { Path = /* path */, Verb = /* verb */ }, context).Start(context);
}

// in the app's folder but not its stores (case-blind, IsStore :85), every verb, the os folder too when it lies inside
// (a dev checkout, the builder writing os/.build); the os folder anywhere else to read and run: no actor, no grant
internal virtual bool Standing(Verb verb, file.filesystem.@this filesystem)
    => IsUnder(filesystem.root).Value && !IsStore(filesystem)
       || IsUnder(filesystem.os).Value && verb is Verb.read or Verb.execute;
```

**The stores' own kind of path (decision 71).** A step's file verbs treat `.data` as outside the app, so `read file %request.file%` in a web goal can't hand a caller `.data/system.sqlite` and the app's key in it: the read goes to `access.check`, PermissionDenied, and the user is asked. plang's stores still open their files there (`store/sqlite/this.cs:104`), through a kind only they hold:

```csharp
// NEW path/file/store/this.cs: the stores' folder lands as this kind (filesystem/this.cs:22), and a path combined
// from it stays this kind. filesystem.store is internal (:38), so only plang's stores ever hold one; a path a step
// names is born a plain file
internal override bool Standing(Verb verb, file.filesystem.@this filesystem) => true;
```

`App(path)` (4a) still answers the app whose folder holds `.data`: an access to it is that app's to give.

`PLang/app/module/access/check.cs`, **NEW**: "check access to /x for write" answers ok or PermissionDenied, so a plang program can ask before it writes.

```csharp
[Action("check")]
public partial class check : IContext
{
    [Code] public partial global::app.module.access.code.IAccess Access { get; }
    [IsNotNull] public partial data.@this<global::app.type.item.path.@this> Path { get; init; }
    [IsNotNull] public partial data.@this</* the verb */> Verb { get; init; }

    public async Task<data.@this> Start()
    {
        // the provider's answer, whole: ok, or PermissionDenied carrying the path and the verb
        return await Access.Check(Path, Verb, Context);
    }
}
```

`PermissionDenied` stays the gate's answer (decision 114): key `PermissionDenied`, 403, now carrying the path and the verb instead of a grant, made by the provider. The actor is gone from every line.

**The verb is path's (decision 72).** The four verbs leave the permission type's file (`type/item/permission/this.cs:21-27`), which becomes the access type:

```csharp
// NEW type/item/path/Verb.cs: what a path is asked to do. The gate, the access type and PermissionDenied all use it
public enum Verb { read, write, delete, execute, }
```

**The kept consent door takes the question only (decision 73).** Today `Ask(string question, Grant request, context, Func<bool, Task<data>> granted)` (`actor/permission/this.cs:69`) takes a grant only to put it in its denial, and both kept callers make a fake one (`identity/code/Default.cs:249`, `"identity:" + name`; `module/build/this.cs:63`) and ignore `granted`. After:

```csharp
// actor/permission/this.cs: the consent door alone. y is Ok; n, no answer, or nobody to answer is the denial
public async Task<data.@this> Ask(global::app.type.item.text.@this question, actor.context.@this context)

// error/PermissionDenied.cs: carries the question the actor said no to
public PermissionDenied(global::app.type.item.text.@this question)
```

"a" goes: nothing is kept. `Consent`'s `verb` parameter and its request go.

### 4d. `give access` (`PLang/app/module/access/give.cs`, **NEW**)

```csharp
/// <summary>Gives an app access to a path, signed by this app's System with this app's key. Anyone may run it: an
/// access signed by an app the path is not in is refused where it is read (4b), so giving what isn't yours gives
/// nothing.</summary>
[Action("give")]
public partial class Give : IContext
{
    /// <summary>The app it is for: its identity, public only.</summary>
    [IsNotNull] public partial data.@this<Identity> Identity { get; init; }
    [IsNotNull] public partial data.@this<global::app.type.item.path.@this> Path { get; init; }
    public partial data.@this<global::app.type.item.list.@this>? Verbs { get; init; }
    /// <summary>For the run only, never saved.</summary>
    [Default(false)] public partial data.@this<global::app.type.item.@bool.@this>? Session { get; init; }
    /// <summary>How long it is good; none: for ever.</summary>
    public partial data.@this<global::app.type.item.duration.@this>? Expires { get; init; }

    public async Task<data.@this> Start()
    {
        // the path is opened where the access's kind is decided, at its birth (58, 59); the other carriers ride in whole
        return await Path.Use(async path =>
        {
            global::app.module.access.type.access.@this access = path.Glob is { } glob
                ? new global::app.module.access.type.access.glob(Identity, path, glob, Verbs, Session, Context)
                : new global::app.module.access.type.access.exact(Identity, path, Verbs, Session, Context);
            // signed with this app's key (Ed25519.cs:26-30), through the composed door (signature/this.cs:97-98 does the same for verify)
            return await new global::app.goal.step.action.composed.@this(
                new global::app.module.signing.sign(Context) { Data = Context.Ok(access), Expires = Expires }, Context).Start(Context);
        });
    }
}
```

`path/this.cs`, **NEW**, internal (no change to path's public surface): the path answers whether it is a pattern (decision 59).

```csharp
// this path's glob when its text holds a wildcard, else null; made on the first ask (pattern 11). Today only a grant
// makes a Glob, from its text (permission/this.cs:67)
internal Glob? Glob => _glob ??= /* a Glob over this path when it holds a wildcard */;
```

## Stage 5 — `/system` handles `PermissionDenied` (decisions 16, 22, 23, 32)

```
os/system/event/PermissionDenied.goal          NEW: in every app (a sub app takes in its maker's, run for its own actor, events.md:70)
- on error key 'PermissionDenied' in any action, request access to %!error.path%, %!error.verb%, then retry
  → on.event { Event = %!app.type.action.on.error%, When = before,
               Action = on.error { Key = 'PermissionDenied', Recovery = [access.request(Path=%!error.path%, Verbs=%!error.verb%)],
                                   RetryCount = 1, Order = GoalFirst } }
  (no Request.goal: the recovery holds the action itself, module/on/error.cs:26-27; decision 65)

os/system/access/HandlePermissionDenied.goal   NEW: Ingi's sketch as plang (decision 64), runs in the app the path is in, as its System
/ Another app (%identity%) was refused %verbs% on %path%, which is in this app. Asks the user; answers the signed
/ access, or PermissionDenied.
HandlePermissionDenied
- ask user 'An app asks to %verbs% %path%. y: for this run, a: always, n: no, or say for how long', write to %answer%
- if %answer% is 'n', throw no access to %path%, %verbs%
- if %answer% is 'y'
    - give access to %identity%, %path%, %verbs% for session, write to %access%
    - return %access%
- if %answer% is 'a'
    - give access to %identity%, %path%, %verbs%, write to %access%
    - return %access%
- system: how long does the user give, user: %answer%, scheme: {days: number}, write to %length%
- give access to %identity%, %path%, %verbs%, expires in %length.days% days, write to %access%
- return %access%
```

Its parameters are the provider's `Request` (61): `%identity%`, the asking app's, public only; `%path%`; `%verbs%`. `give` names who the access is for (its `Identity` is `[IsNotNull]`, 59), the goal returns the signed access for the provider's `Add`, and the `y` and `a` branches end the goal, so the LLM is asked only for an answer in words.

`request access` (`PLang/app/module/access/request.cs`, **NEW**):

```csharp
/// <summary>Asks the app the path is in for access, for this app. Each app answers whether the path is in its folder
/// (4a), so the request reaches the nearest that holds it, up to the root (decisions 16, 18). That app runs its
/// /system/access/HandlePermissionDenied as its own System, so what it gives is signed with its key. What comes back is kept in
/// this app's accesses, as the access says.</summary>
[Action("request")]
public partial class Request : IContext
{
    [Code] public partial global::app.module.access.code.IAccess Access { get; }
    [IsNotNull]
    public partial data.@this<global::app.type.item.path.@this> Path { get; init; }
    public partial data.@this<global::app.type.item.list.@this>? Verbs { get; init; }

    public async Task<data.@this> Start()
    {
        // the provider answers, as it answers check (4c); the carriers ride in whole (decision 61)
        return await Access.Request(Path, Verbs, Context);
    }
}

// the access module's provider (IAccess), NEW member beside Check (4b): a custom provider answers a request its own way
public async Task<data.@this> Request(data.@this<global::app.type.item.path.@this> path,
    data.@this<global::app.type.item.list.@this>? verbs, global::app.actor.context.@this context)
{
    // the path is opened where its value is used: to find the app it is in (4a); one that didn't resolve is the
    // answer as it is
    return await path.Use(async path =>
    {
        // that app's System runs its handler, so what it gives is signed with that app's key (decision 60)
        var actor = context.App.App(path).actor.list.System;
        // its own /system goal before the os's (goal/list/this.cs:198). The user may delete it: a miss is NotFound
        // (404), which rides into the call whole and is the answer as it is
        var goal = await actor.App.goal.list.Find("/system/access/HandlePermissionDenied");
        // goal.call through the composed door, started in that app's System context; the verbs and this app's
        // identity ride in whole as its parameters
        var access = await new global::app.goal.step.action.composed.@this(
            new global::app.module.goal.Call(actor.Context) { Name = goal, Parameter = /* path, verbs, identity */ },
            actor.Context).Start(actor.Context);
        // a refusal or a 404 is the answer as it is; a signed access joins this app's accesses (saved unless Session)
        return await Add(access, context);
    });
}
```

The handler runs in the app the path is in, in that app's context. An inherited event would run in the asker's context and sign with the asker's key (`events.md:70`), so an inherited event can't be used here.

**The event retries (decision 62).** Today an app-wide error event runs only a goal call (`event/call/this.cs:61-63`, `EventNoGoalCall`): it has no key filter, and its answer is never the failure handed back, so it takes every failure (`event/on/before.cs:67`) and never runs the failed action again. `on.event` takes an `on.error` clause as its action, and the clause runs on the action the moment came for (`goal/step/action/this.cs:215` hands it, `on.error.before.Catch(this, …)`). So the clause's own code does the rest, unchanged (`module/on/error.cs`): a failure whose key isn't `PermissionDenied` is handed back as it is (`:59`) and the next event sees it; a `PermissionDenied` runs `Request`, then the action again (`GoalFirst`, `:70-94`); a refusal or a 404 lets the retry fail with `PermissionDenied` again, the refusal in that error's list (`Chain`, `:128-131`); the retry's own `PermissionDenied` doesn't run the event again (`before.cs:64-65`, an event already running in this flow is passed by). The user's step names no retry.

**The held action answers which event runs it (decision 63).** An action is born its kind when its module registers it: a clause is `goal.step.action.clause.@this` (`module/this.cs:207-210`). So `on.event` asks the action, one virtual, and the clause overrides it; `on.event` has no `if`.

```csharp
// module/on/event.cs, Start (today :74-79, which always makes a call event): the held action answers
return data.@this<global::app.@event.@this>.From(await When.Use(when => Action.Use(action => Sub.Use(async sub =>
{
    var @event = await Context.Actor!.@event.Add(action.Event(item, moment.Name, when.Value, __action!, Context.Actor!, sub.Value));
    return (data.@this)Context.Ok<global::app.@event.@this>(@event);
}))));

// goal/step/action/this.cs, NEW virtual: the event that runs this action on item's moment, bound by the on.event action
// `action`; a goal call is a call event, as today (event/call/this.cs:16)
internal virtual global::app.@event.@this Event(global::app.type.item.@this item, string name, global::app.@event.When when,
    global::app.goal.step.action.@this action, global::app.actor.@this actor, global::app.@event.Sub sub)
    => new global::app.@event.call.@this(item, name, when, action, actor, sub);

// goal/step/action/clause/this.cs, NEW override: a clause event made through its handler (IClause), as Attach makes
// a step's own (:24); it runs the clause on the action the moment hands it (goal/step/action/this.cs:215)
internal override global::app.@event.@this Event(global::app.type.item.@this item, string name, global::app.@event.When when,
    global::app.goal.step.action.@this action, global::app.actor.@this actor, global::app.@event.Sub sub)
    => /* this clause's event over item's moment, held for actor, taken in by a sub app as sub says */;
```

Today's clause event holds the one action it follows (`event/clause/this.cs:11`, `_action`) and fires on it (`:33`). The moment already hands that action as its item (`goal/step/action/this.cs:214-215`), so the coder makes it fire on the action the moment hands it, typed, with no cast and no `is`: one clause event then serves a step's own `on error` and the app-wide one.

## Stage 6 — a value says who signed it (decision 34)

`%x!signature.identity%` already answers who signed, verified first (`type/item/signature/this.cs:90-102`). But it answers text (`:104-105`):

```csharp
/// <summary>The signing identity (public-key name).</summary>
public text Identity { get; }
```

After, with the same door and the same verify first (decision 66):

```csharp
/// <summary>Who signed: <c>%x!signature.identity%</c>, read only after the Data it signs verifies. The Identity
/// itself, so it compares by its key (1a). A step can't reach its private key (44).</summary>
public Identity Identity { get; }

// signing/code/Ed25519.cs:60, just signed: the identity that signed, whole (the one it is handed, 1e)
identity: identity,

// data/schema/signature.cs:99-101, read off the wire: the Identity read from its "identity" field, as an identity
// reads itself; it has no private key, since it is someone else's
```

A signature points at its signer, never owns it (decision 83). It writes the identity by what finds it, its public key, as the snapshot view writes a value something finds (`View.cs:226-230`), so no view ever writes a private key from a signature:

```csharp
// identity.cs, NEW: what finds an identity is its public key
internal override ValueTask<global::app.type.item.@this?> Key(global::app.actor.context.@this context)
    => new(new global::app.type.item.text.@this(PublicKey, context.App.type.list[typeof(global::app.type.item.text.@this)]));

// signature/this.cs:243: who signed, by what finds it
w.Name("identity"); await (await Identity.Key(w.Context))!.Output(w);
```

It reads back as a text read as a key (36). The signed bytes (`this.Wire.cs:38`, today `Identity.ToString()`) cover the identity in that same form, so no part of it travels unsigned. Verify reads the key only at the NSec boundary: `signature.Identity.PublicKey` (`Ed25519.cs:205`, today `ToString()`). No old form is kept. Then `if %price!signature.identity% is %TrustedService%` compares by key, `Made` can go (1a), and nothing is added to `data`.
