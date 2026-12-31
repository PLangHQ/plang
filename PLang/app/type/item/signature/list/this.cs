namespace app.type.item.signature.list;

/// <summary>
/// Everyone who signed a value — <c>%x!signature%</c>. Read alone it is the one next to the data, who wrote it;
/// <c>%x!signature.list%</c> is all of them, from the data outwards. Who sent it is the Data's to say
/// (<c>%x!sender%</c>). It holds the outermost, which is over the others, never a copy of them.
/// </summary>
public sealed class @this : global::app.type.item.@this
{
    /// <summary>How many may stand on the data, over each other. Each is checked, so whoever sends them chooses the work. The
    /// one a message is sent under, or that encrypting makes, lies over them and isn't counted.</summary>
    internal const int Max = 256;

    /// <summary>A value's own node, never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    // the outermost; none only where nobody signed the value
    private readonly signature.@this? _top;

    /// <summary><paramref name="top"/> and those it is over, on data that came in under <paramref name="sender"/>'s; none for
    /// data made here. Its type is that of the one it is read as, so kept as a value it is a signature.</summary>
    internal @this(signature.@this top, signature.@this? sender = null) : base(top.Type)
    {
        _top = top;
        Sender = sender;
    }

    /// <summary>The one the message or file their data came in was sent under. It is none of them, but where nobody else had
    /// signed the data.</summary>
    internal signature.@this? Sender { get; }

    /// <summary>The one the data is written under: the one the app made now over its own record, which holds these, else the
    /// last of these.</summary>
    internal signature.@this Outermost => Sender is { Arrived: false } ? Sender : Top;

    /// <summary>How deep a json writer goes to write the data under <see cref="Outermost"/>: a level more for each of these
    /// when they lie in the app's own record, and one for that record.</summary>
    internal int Depth => Outermost.Depth + (ReferenceEquals(Outermost, _top) ? 0 : All.Length + 1);

    // Each that lies over no other's signature but its own chain: the sender's, and these where the sender's isn't over them
    // but over a record that holds them
    private System.Collections.Generic.IEnumerable<signature.@this> Heads
        => Sender is not { } sender || ReferenceEquals(sender, _top) ? [Top]
            : ReferenceEquals(sender.Under, _top) ? [sender] : [sender, Top];

    /// <summary>Why these, as they arrived on <paramref name="data"/>, don't hold for it, null when they all do: the sender's
    /// first, so a damaged copy costs one signature's work.</summary>
    internal async System.Threading.Tasks.Task<global::app.error.@this?> Check(global::app.data.@this data)
    {
        foreach (var signature in Heads)
            if (await signature.Check(data) is { } refused) return refused;
        return null;
    }

    /// <summary>Why these don't cover <paramref name="data"/>, which they came out of an encryption on, their time aside; null
    /// when they do.</summary>
    internal global::app.error.@this? Holds(global::app.data.@this data)
    {
        foreach (var signature in Heads)
            if (signature.Holds(data, data.Context) is { } refused) return refused;
        return null;
    }

    /// <summary>What <c>%x!signature%</c> is of a value nobody signed: nothing alone, and its <c>.list</c> has no rows. A Data
    /// never holds this one. Born holding the app's <paramref name="type"/> signature.</summary>
    internal @this(global::app.type.@this type) : base(type)
    {
    }

    /// <summary>The outermost, who signed last: the one a new one goes over, and the one the data is written under.</summary>
    internal signature.@this Top => _top!;

    /// <summary>The one next to the data: who wrote it.</summary>
    internal signature.@this First
    {
        get
        {
            var first = Top;
            while (first.Under is { } under) first = under;
            return first;
        }
    }

    /// <summary>All of them, from the data outwards.</summary>
    internal signature.@this[] All => _top?.Chain ?? [];

    /// <summary>Why <paramref name="count"/> of them can't lie over each other on data; null when they can.</summary>
    internal static global::app.error.@this? Refusal(int count)
        => count <= Max ? null : new global::app.error.ActionError(
            $"no more than {Max} signatures can lie over each other on data, and these would be {count}", "SignatureTooDeep", 400);

    /// <summary>Whether the data came in a record of the sender's own that holds it under these.</summary>
    internal bool IsInRecord => Sender is { Under: null, Record: not null } && !ReferenceEquals(Sender, _top);

    /// <summary>Puts what that record says about <paramref name="data"/>'s value and those inside it on them; why, when it
    /// can't. Asked where the record is the app's own, and was checked. A file's is read as it came, in the view that crosses:
    /// it says no more than that shows.</summary>
    internal async System.Threading.Tasks.Task<global::app.error.@this?> Put(global::app.data.@this data)
        => IsInRecord ? await new global::app.data.inside.@this(Sender!.Record!, Sender.View.Shown, data.Context).Put(data) : null;

    /// <summary>Whether <paramref name="data"/>, which these are on, is written in <paramref name="view"/> under the one it
    /// has, and not signed anew by the app: only a row that was signed for plang's own store (a setting, a permission its
    /// giver signed), whoever signed it. An encrypted value that was read is always signed anew, since the one it came in
    /// under may say that the app closed it; and so is a run, since one on it may say that it is the app's.</summary>
    internal bool Stays(global::app.data.@this data, global::app.View view)
        => ReferenceEquals(view, global::app.View.Store) && Top is { Under: null, IsRow: true }
           && data.Peek() is not global::app.module.crypto.type.encryption.@this { Arrived: true } && data.Type?.View == null;

    /// <summary>Those but the ones <paramref name="identity"/> made on top, up to the first of somebody else's, which one
    /// over it covers; null when none is left.</summary>
    internal @this? Without(global::app.module.identity.Identity identity)
    {
        var top = _top;
        while (top != null && top.Identity.Equals(identity)) top = top.Under;
        return top == null ? null : new(top);
    }

    /// <summary>Every one, from the data outwards — a list of signatures made by the asker's types.</summary>
    [global::app.LlmBuilder]
    public global::app.type.item.list.@this<signature.@this> list(global::app.actor.context.@this context)
        => new global::app.type.item.list.@this<signature.@this>(
            All.Select(signature => context.Ok(signature)),
            context.App.type.list[typeof(global::app.type.item.list.@this<signature.@this>)]);

    /// <summary>Read alone, the one next to the data.</summary>
    internal override bool IsFinal => false;

    /// <summary>Whether nobody signed.</summary>
    public override bool IsNull => _top == null;

    /// <summary>The one next to the data, alone: it holds none of the others. Nothing, when nobody signed.</summary>
    public override System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
        => new(_top == null ? data.Empty : First);

    /// <summary><c>.list</c> is every one; any other step walks the one next to the data.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
        => string.Equals(key, nameof(list), System.StringComparison.OrdinalIgnoreCase)
            ? new global::app.data.@this(key, list(parent.Context), parent: parent)
            : await (await Value(parent)).Get(parent, key);

    /// <summary>Written, it is the one it is read as.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        if (_top != null) return First.Output(writer);
        writer.Null();
        return default;
    }

    public override string ToString() => _top == null ? "" : First.ToString()!;
}
