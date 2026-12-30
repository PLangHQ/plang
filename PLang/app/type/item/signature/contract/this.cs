namespace app.type.item.signature.contract;

/// <summary>
/// What a signature asserts, as its signer worded it — <c>%x!signature.contract%</c>. Read alone it is the first;
/// <c>%x!signature.contract.list%</c> is every one, in the order they were signed. They go out readable, so none is a
/// secret.
/// </summary>
public sealed class @this : global::app.type.item.@this
{
    private readonly string[] _contract;

    /// <summary>A signature's own node, never LLM vocabulary — kept out of the catalog.</summary>
    public static bool Internal => true;

    /// <summary>The contracts <paramref name="text"/> words, born holding the app's <paramref name="type"/> for it.</summary>
    internal @this(System.Collections.Generic.IEnumerable<string> text, global::app.type.@this type) : base(type)
    {
        _contract = [.. text];
    }

    /// <summary>Each as it was signed, in order.</summary>
    internal System.Collections.Generic.IReadOnlyList<string> Text => _contract;

    /// <summary>Whether any begins with <paramref name="word"/>, case aside.</summary>
    internal bool Begins(string word)
        => _contract.Any(contract => contract.StartsWith(word, System.StringComparison.OrdinalIgnoreCase));

    /// <summary>Every one, in order — a list of text, each made by the asker's types.</summary>
    [global::app.LlmBuilder]
    public global::app.type.item.list.@this<global::app.type.item.text.@this> list(global::app.actor.context.@this context)
    {
        var text = context.App.type.list[typeof(global::app.type.item.text.@this)];
        return new global::app.type.item.list.@this<global::app.type.item.text.@this>(
            _contract.Select(contract => context.Ok(new global::app.type.item.text.@this(contract, text))),
            context.App.type.list[typeof(global::app.type.item.list.@this<global::app.type.item.text.@this>)]);
    }

    /// <summary>Read alone, the first.</summary>
    internal override bool IsFinal => false;

    /// <summary>The first as text; the null value when it asserts none.</summary>
    public override System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
        => new(_contract.Length == 0 ? data.Empty
            : new global::app.type.item.text.@this(_contract[0], data.Context.App.type.list[typeof(global::app.type.item.text.@this)]));

    /// <summary><c>.list</c> is every one; any other step walks the first.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
        => string.Equals(key, nameof(list), System.StringComparison.OrdinalIgnoreCase)
            ? new global::app.data.@this(key, list(parent.Context), parent: parent)
            : await (await Value(parent)).Get(parent, key);

    /// <summary>Every one, as bare strings: what is signed and what crosses are the characters.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        writer.BeginArray(-1);
        foreach (var contract in _contract) writer.String(contract);
        writer.EndArray();
        return default;
    }

    public override string ToString() => string.Join(",", _contract);
}
