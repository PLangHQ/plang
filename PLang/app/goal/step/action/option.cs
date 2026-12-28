namespace app.goal.step.action;

/// <summary>
/// The options one run of an action is given, as an event bound before it reads them (<c>%!data.path%</c>): each is worked
/// out when it is read, and that one alone, with the variables where its step is, never those of whoever reads it. Read
/// whole (<c>%!data%</c>) it is a dict of them all, as they are then. Nothing is worked out before a read; an event whose
/// goal runs on its own reads it whole as it starts. Stores no context: the Data it was handed over in is the step's, and passes its own.
/// </summary>
internal sealed class option : global::app.type.item.@this
{
    private readonly @this _action;
    // the action's own frame: a read stands in it, whatever runs around the reader
    private readonly global::app.call.@this? _frame;
    // the action's options once bound, each not yet worked out; made by the first read
    private List<global::app.error.ParamSnapshot>? _options;

    /// <summary>The options of <paramref name="action"/>, running in <paramref name="context"/>'s current frame.</summary>
    internal option(@this action, actor.context.@this context)
        : base(context.App.type.list[typeof(global::app.type.item.dict.@this)])
    {
        _action = action;
        _frame = context.call.Current;
    }

    /// <summary>The option <paramref name="key"/> names, worked out now; any other name is the dict's to answer.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
    {
        var context = parent.Context;
        Stand(context);
        if (await Bound(context) is { } failed) return failed;
        if (_options!.Find(option => string.Equals(option.Name, key, StringComparison.OrdinalIgnoreCase)) is { } named)
            return await Settled(named, context);
        var whole = await Whole(context);
        return await whole.Peek().Get(whole, key);
    }

    /// <summary>All of them, worked out now: a dict, each under its name. One that can't be read holds why, so only a read
    /// of it fails.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this?> Get(actor.context.@this ctx)
    {
        Stand(ctx);
        return await Bound(ctx) ?? await Whole(ctx);
    }

    /// <summary>The dict of them all; why, on <paramref name="data"/>, when the action can't be bound.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
    {
        var whole = await Get(data.Context);
        if (whole!.Success) return whole.Peek();
        data.Fail(whole.Error!);
        return data.Empty;
    }

    /// <summary>Its variables may change between two reads, so no read's answer is kept.</summary>
    public override bool Cacheable => false;

    internal override bool IsFinal => false;

    internal override async System.Threading.Tasks.ValueTask<global::app.data.@this?> Fact(string key, global::app.data.@this parent)
        => await Get(parent.Context) is { Success: true } whole ? await whole.Peek().Fact(key, whole) : null;

    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        var whole = await Get(writer.Context);
        if (!whole!.Success) throw new global::app.error.AppException(whole.Error!);
        await whole.Peek().Output(writer);
    }

    /// <summary>One run's options are live: a copy of them is them.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    public override string ToString() => $"(the options of {_action.Module.Name}.{_action.Name})";

    // This flow stands in the action's frame until the method that asks returns: what an async method sets in its flow is
    // undone as it does.
    private void Stand(actor.context.@this context) => context.call.Leave(context.call.Current!, _frame);

    // Binds the action once; the failure when it can't be, null when it is.
    private async Task<global::app.data.@this?> Bound(actor.context.@this context)
    {
        if (_options != null) return null;
        var (handler, unbound) = await _action.Bind(context);
        if (handler == null) return context.Error(unbound!);
        _options = handler.SnapshotParams();
        return null;
    }

    private async Task<global::app.data.@this> Whole(actor.context.@this context)
    {
        var dict = new global::app.type.item.dict.@this(Type);
        foreach (var option in _options!) dict = dict.Set(await Settled(option, context));
        return new("!data", dict, context: context);
    }

    // An option as it is here and now, not opened (data.Settle): one that names a variable is its name as the step writes
    // it, never what the variable holds; one left out is its setting or its default, else null.
    private async Task<global::app.data.@this> Settled(global::app.error.ParamSnapshot option, actor.context.@this context)
    {
        if (option.FinalValue is not global::app.data.@this data) return new(option.Name, option.FinalValue, context: context);
        if (data is { IsInitialized: false, Success: true }) return context.Null(option.Name);
        if (_action.Module[_action.Name]?.Property[option.Name] is { IsName: true } && data.Peek().Variable is [var name, ..])
            return new(option.Name, name.Text, context: context);
        return (await data.Settle()).Copy(option.Name);
    }
}
