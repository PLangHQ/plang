namespace app.type.item.variable.code;

/// <summary>
/// A position or key in brackets: <c>[0]</c> and <c>["k"]</c> are literals (a number, a text); a
/// bare path (<c>[idx]</c>, <c>[askInfo.gui]</c>) or <c>[%i%]</c> is a variable with its own code,
/// resolved at run. The container is handed the key's letters, so a secret is no key: two of them would share a slot.
/// </summary>
public sealed class Index : Hop
{
    /// <summary>The key: a number, a text, or a variable.</summary>
    public global::app.type.item.@this Key { get; }

    internal Index(string text, global::app.type.item.@this key, Hop? next, global::app.type.@this type) : base(text, next, type) => Key = key;

    public override string Kind => "index";

    /// <summary>A literal key holds no variable; a variable key is own when it is.</summary>
    internal override bool IsProgram => Inside.All(v => v.IsProgram);

    /// <summary>A lookup when its key is one: a key that calls a method calls it at each read.</summary>
    internal override bool IsLookup => Inside.All(v => v.Code.IsLookup);

    internal override IEnumerable<variable.@this> Inside => Key.Variable;

    /// <summary><c>{"number": 0}</c>, <c>{"text": "k"}</c>, or <c>{"variable": [the key]}</c>.</summary>
    protected override async System.Threading.Tasks.ValueTask Piece(global::app.type.format.IWriter writer)
    {
        writer.BeginObject();
        if (Key is variable.@this named)
        {
            writer.Name("variable");
            await new variable.serializer.Entry().Write(writer, [named]);
        }
        else
        {
            writer.Name(Key.Type.Name);
            await Key.Output(writer);
        }
        writer.EndObject();
    }

    /// <summary>What a list or a dict of one type is of; whether a list has so many rows isn't its type's to say. A text is a
    /// field's name (<c>["a"]</c> is <c>.a</c>), but on a list a row.</summary>
    internal override global::app.type.@this? Of(global::app.type.@this type)
        => Key is global::app.type.item.text.@this name && type.kind is not global::app.type.item.list.kind.element.@this
            ? Field(type, name.ToString()) : Type.Types!.schema.Each(type) ?? base.Of(type);

    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Start(
        global::app.data.@this? previous, global::app.actor.context.@this context)
    {
        if (previous is null) return context.NotFound(Text);
        var key = await Resolve(context);
        if (!key.Success) return key;
        return await previous.Peek().Get(previous, await (await key.Value()).Letters(context), isIndex: true);
    }

    /// <summary>Its slot is the parent's child at the key, kept by the parent for the write.</summary>
    internal override async System.Threading.Tasks.ValueTask<global::app.data.@this> Slot(
        global::app.data.@this parent, global::app.actor.context.@this context)
    {
        var key = await Resolve(context);
        if (!key.Success) return key;
        return await parent.Peek().Child(parent, await (await key.Value()).Letters(context), isIndex: true);
    }

    public override System.Threading.Tasks.ValueTask<global::app.data.@this> Set(
        global::app.data.@this? parent, object? value, global::app.actor.context.@this context)
        => Set(parent, value, context, binding: false, Asked.All);

    internal override async System.Threading.Tasks.ValueTask<global::app.data.@this> Set(global::app.data.@this? parent, object? value,
        global::app.actor.context.@this context, bool binding, Asked asked)
    {
        if (parent is null) return context.NotFound(Text);
        var key = await Resolve(context);
        if (!key.Success) return key;
        // a key is never kept beside the value, so whose binding it is says nothing
        return await Put(parent, await (await key.Value()).Letters(context), isIndex: true, value, context, binding: false, asked);
    }

    private protected override async System.Threading.Tasks.ValueTask<string> Place(global::app.actor.context.@this context)
    {
        var key = await (await (await Resolve(context)).Value()).Letters(context);
        return int.TryParse(key, out var at) ? $"[{at}]" : key;
    }

    // The key's value: a literal is itself; a variable key is what it holds, never the literal text of its name. One that
    // isn't there is the variable's error (Missing), one that holds nothing the program's (IndexNotSet).
    private async System.Threading.Tasks.ValueTask<global::app.data.@this> Resolve(global::app.actor.context.@this context)
    {
        if (Key is not variable.@this named) return context.Ok(Key);
        if (await named.Missing(context) is { } missing) return context.Error(missing);
        var key = await named.Start(context);
        if (key.IsInitialized && key.Peek() is not global::app.type.item.@null.@this) return key;

        // a key that is a path says what its root is, by its type and never its value, which may be a secret
        var root = named.Code.Root;
        var why = root.Next != null && await context.Variable.Get(root.Name) is { IsInitialized: true } held
            ? $" (%{root.Name}% is a {held.Type.Name})" : "";
        return context.Error(new global::app.error.@this(
            $"cannot navigate {Text}: the index {named.Text} holds nothing{why}", "IndexNotSet", 400));
    }
}
