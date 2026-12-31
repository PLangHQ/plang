namespace app.module.webserver.type.request.part;

/// <summary>
/// A part of what a request sent (<c>%!user.data%</c>, <c>%!user.cookie%</c>, <c>%!user.header%</c>), not yet read: the
/// first who asks reads it, once, and every asker gets the value it is. One that can't be read answers why to each.
/// </summary>
internal sealed class @this : global::app.type.item.@this
{
    /// <summary>A request makes one: no step names it as a type.</summary>
    public static bool Internal => true;

    private readonly System.Lazy<System.Threading.Tasks.Task<global::app.data.@this>> _value;

    /// <summary>The part <paramref name="read"/> reads, of <paramref name="type"/> until it is.</summary>
    internal @this(global::app.type.@this type, System.Func<System.Threading.Tasks.Task<global::app.data.@this>> read) : base(type)
        => _value = new(read);

    /// <summary>The type of the value it is, once it is read.</summary>
    protected internal override global::app.type.@this Type
        => _value is { IsValueCreated: true, Value: { IsCompletedSuccessfully: true, Result: { Success: true } read } } ? read.Peek().Type : base.Type;

    /// <summary>The value it is; why, on <paramref name="data"/>, when it can't be read.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
    {
        var read = await _value.Value;
        if (read.Success) return read.Peek();
        data.Fail(read.Error!);
        return data.Empty;
    }

    /// <summary>One step into the value it is.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
        => await parent.Value() is var value && parent.Success ? await value.Get(parent, key) : parent;

    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key, bool isIndex)
        => await parent.Value() is var value && parent.Success ? await value.Get(parent, key, isIndex) : parent;

    internal override bool IsFinal => false;

    internal override async System.Threading.Tasks.ValueTask<global::app.data.@this?> Fact(string key, global::app.data.@this parent)
        => await _value.Value is { Success: true } read ? await read.Peek().Fact(key, parent) : null;

    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        var read = await _value.Value;
        if (!read.Success) throw new global::app.error.AppException(read.Error!);
        await read.Peek().Output(writer);
    }

    /// <summary>What came in is one thing: a copy of it is it.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    public override string ToString() => "(a part of the request, not read yet)";
}
