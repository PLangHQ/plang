using Signatures = global::app.type.item.signature.list.@this;

namespace app.snapshot;

/// <summary>
/// A run's state: the app written in the snapshot view, and read back the same way. Taken, it holds the app, its one
/// member: the root is where the app lives, so it is written whole there, each object writing its own tagged members
/// (an actor under the app's actors, its context, its variables and its calls), and anything that points at an object
/// writes what finds it (<see cref="global::app.type.item.@this.Key"/>). Read back, it holds what the app wrote, until a
/// resume reads it onto the app it goes on in, each object reading itself back. A template comes back only from bytes the
/// gate trusts (<see cref="global::app.type.item.source"/>), so a template inside it comes back literal: the bytes' origin
/// is not known below the snapshot's reader.
/// </summary>
[global::app.Attributes.PlangType("snapshot")]
public sealed partial class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>, IView<@this>
{
    /// <summary>A snapshot is written and read in the snapshot view: a run's state at rest.</summary>
    public static global::app.View View => global::app.View.Snapshot;

    /// <summary>The actor context this snapshot is born in: what it holds answers as it.</summary>
    public global::app.actor.context.@this Context { get; }

    // The app: the live app when taken, what it wrote when read back (its bytes until a navigation opens them); null
    // when the snapshot holds nothing.
    private global::app.type.item.@this? _app;

    /// <summary>A snapshot of <paramref name="app"/>, born in <paramref name="context"/>: the live app taken, or what an
    /// app wrote, read back (<paramref name="arrived"/>).</summary>
    internal @this(global::app.type.item.@this? app, global::app.actor.context.@this context, bool arrived = false)
        : base(context.App.type.list[typeof(@this)])
    {
        Context = context;
        Arrived = arrived;
        _app = app;
    }

    /// <summary>What the first signature on a run the app saved asserts. No program's contract begins so.</summary>
    internal const string Contract = "plang snapshot";

    /// <summary>It was read, not taken or edited here.</summary>
    internal bool Arrived { get; }

    /// <summary>What a signature of the app's says of this one when the app takes it, or a step signs it: that it is the
    /// app's run. Null for one that was read, whoever wrote it.</summary>
    internal string? Asserted => Arrived ? null : Contract;

    /// <summary>Why this run, held by <paramref name="data"/>, doesn't go on in this app; null when it does. It goes on when
    /// the first signature on it says it is the app's run, it was signed here or came in under a sender, and everyone who
    /// signed it, the sender too, is an identity of the app's in use (a rotated default is; an archived one isn't). Whether
    /// a signature on it is past its end isn't asked.</summary>
    internal async System.Threading.Tasks.Task<global::app.error.@this?> Refusal(global::app.data.@this data,
        global::app.actor.context.@this context)
    {
        if (data.Signature is not { } signatures)
            return new global::app.error.@this($"%{data.Name}% is not signed: a run goes on only from a snapshot this app saved",
                "SnapshotUnsigned", 403);
        var (identities, missing) = context.App.Code.Get<global::app.module.identity.code.IIdentity>();
        var listed = identities == null ? null : await identities.List(context);
        // with no list nobody can say whose run it is, and one that answered nothing gave no error of its own
        if (listed == null || await listed.Value() is not { } list)
            return missing ?? listed?.Error ?? new global::app.error.@this(
                "the app's identities were asked for and none were given, so nothing says whose run this is", "IdentitiesMissing", 500);
        foreach (var signature in signatures.All.Append(data.Sender ?? signatures.First))
            if (!(await list.Contains(signature.Identity, context)).Value)
                return new global::app.error.@this(
                    $"%{data.Name}% was signed or sent by '{signature.Identity}', which is none of this app's identities: a snapshot goes on only in the app that saved it",
                    "SnapshotNotTheApps", 403);
        if (signatures.First.Contract is not { } contract || !contract.Text.SequenceEqual([Contract]))
            return new global::app.error.@this(
                $"%{data.Name}% isn't signed as a run this app saved: a run goes on only from a snapshot it saved (`save snapshot`), or one a step changed and signed",
                "SnapshotNotTheApps", 403);
        if (data.Sender == null && signatures.First.Arrived)
            return new global::app.error.@this(
                $"%{data.Name}% was inside something else, so nothing says who sent it: a run goes on only from a snapshot that came by itself",
                "SnapshotNotTheApps", 403);
        return null;
    }

    /// <summary>Those of <paramref name="signatures"/>, on this run held by <paramref name="data"/>, that a new one of the
    /// app's goes over; null for none. A run that goes on stays one that does: all of them. On one that doesn't, none may be
    /// left that would say it is the app's run once the app has sent it: when only the app's identities signed it, in use or
    /// archived, they go. Somebody else's among them stops it for good, so there, and where nothing says so, it is what
    /// <paramref name="over"/> answers, as for any value.</summary>
    internal async System.Threading.Tasks.Task<Signatures?> Under(global::app.data.@this data, Signatures signatures,
        System.Func<Signatures, Signatures?> over, global::app.actor.context.@this context)
    {
        if (await Refusal(data, context) == null) return signatures;
        if (signatures.First.Contract?.Begins(Contract) != true) return over(signatures);
        var setting = await context.Setting.Get<global::app.module.signing.setting.@this>();
        foreach (var signature in signatures.All)
            if (!await setting.IsOwn(signature, context)) return over(signatures);
        return null;
    }

    /// <summary>Reads what the app wrote onto <paramref name="app"/>, the app the run goes on in: each object it holds
    /// reads itself back (<see cref="global::app.type.item.kind.reflection.@this"/>'s read onto a host). What can't come
    /// back is the answer, its error whole.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Read(global::app.@this app, global::app.actor.context.@this context)
    {
        // a snapshot that holds nothing leaves the app as it is
        if (_app is not { } value) return context.Ok();
        // what the app wrote names locations (a frame's goal): each is loaded into the app the run goes on in first, so
        // the read that follows finds what it names held. One opened and edited (a navigation) is written again first, and
        // read back from what it wrote: each object made again from the structure as it is now, never the objects the
        // navigation made (a frame born with the step its place named before the edit).
        try
        {
            // the app's name, read now: what the snapshot names its app by is checked against it while the read can't wait
            await app.Name(context);
            // each actor's events, loaded now: what the snapshot kept of them binds as it is read, after their system
            // events and their maker's
            foreach (var actor in app.actor.list.Items()) await actor.@event.Loaded();
            var written = value as global::app.type.item.wire.@this ?? await global::app.type.item.wire.@this.Of(value, View, context);
            if (written is { Raw: string raw })
            {
                var loaded = await View.Load(app.type.list[typeof(global::app.@this)], raw, context);
                if (!loaded.Success) return loaded;
            }
            if (View.Make(context.App.type.list[typeof(global::app.type.item.dict.@this)], written, context) is not global::app.type.item.dict.@this dict)
                return context.Error(new global::app.error.@this(
                    $"the snapshot's app reads as a {value.Type.Name}, not what an app writes", "SnapshotRowUnread", 400));
            ((global::app.type.item.kind.reflection.@this)context.App.type.list["item"].kind["*"]!).Read(dict, app, context, View);
            return context.Ok();
        }
        catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
    }

    /// <summary>A copy holds a copy of its app, born in the same context: a live app is its own copy.</summary>
    protected internal override global::app.type.item.@this Clone() => new @this(_app?.Clone(), Context, Arrived);

    /// <summary>A snapshot is truthy when the app it holds is.</summary>
    public override bool IsTruthy() => _app?.IsTruthy() == true;

    /// <summary>A snapshot that holds nothing is empty.</summary>
    public override System.Threading.Tasks.ValueTask<bool> IsEmpty(global::app.actor.context.@this context) => new(!IsTruthy());

    /// <summary>A snapshot writes its app under <c>app</c>, whole — it is where the app lives, never its key — in the
    /// snapshot's own view whatever view writes it: a writer in another view (a .plang file, the wire) takes the bytes
    /// the snapshot's view writes. The app writes itself: a live app its members, what an app wrote as it was read its
    /// bytes relayed, one opened and edited its rows as the snapshot writes them.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        if (writer.View != View)
        {
            await writer.Write(await global::app.type.item.wire.@this.Of(this, View, writer.Context));
            return;
        }
        writer.BeginObject();
        if (_app is { } app)
        {
            writer.Name("app");
            await writer.Write(app);
        }
        writer.EndObject();
    }
}
