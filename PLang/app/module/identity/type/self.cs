namespace app.module.identity;

/// <summary>
/// The app's identity, by reference: what <c>%MyIdentity%</c> is. It holds nothing and never becomes an identity. Each
/// door it is used through (its value, a member read by name, its write, a compare) asks the identity code, in the
/// asker's app, for the identity the app signs as now, and answers through that one. So whatever holds it (a local
/// run's User, a variable set from <c>%MyIdentity%</c>) sees a new default at once.
/// </summary>
public sealed class Self : global::app.type.item.@this
{
    /// <summary>The app's identity, born holding <paramref name="type"/>: the app's identity type.</summary>
    public Self(global::app.type.@this type) : base(type) { }

    // the identity the asker's app signs as now: the identity code's default, asked as its System
    private static async System.Threading.Tasks.Task<data.@this<Identity>> Target(global::app.actor.context.@this context)
    {
        var (code, missing) = context.App.Code.Get<global::app.module.identity.code.IIdentity>();
        if (code == null) return context.Error<Identity>(missing!);
        return await code.Default(context.App.actor.list.System.Context);
    }

    /// <summary>Asked each time: the holding Data never keeps the identity in its place.</summary>
    public override bool Cacheable => false;

    internal override bool IsFinal => false;

    /// <summary>The identity the app signs as now, whole.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
    {
        var target = await Target(data.Context);
        if (target.Peek() is Identity identity) return identity;
        data.Fail(target.Error!);
        return data.Empty;
    }

    /// <summary>A member read by name (<c>%MyIdentity.publicKey%</c>) is the identity's.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
    {
        var target = await Target(parent.Context);
        return target.Peek() is Identity identity ? await identity.Get(parent, key) : parent.Context.Error(target.Error!);
    }

    /// <summary>Writes the identity the app signs as now.</summary>
    protected internal override async System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        var target = await Target(writer.Context);
        if (target.Peek() is not Identity identity) throw new global::app.error.AppException(target.Error!);
        await identity.Output(writer);
    }

    /// <summary>Above an identity's 120, so with a pointer on either side of <c>is</c> it drives, and compares as the
    /// identity it points at.</summary>
    public override int Rank => 130;

    protected override async System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this item,
        global::app.actor.context.@this context)
    {
        var target = await Target(context);
        if (target.Peek() is not Identity identity) throw new global::app.error.AppException(target.Error!);
        return await identity.Compare(item, context);
    }

    /// <summary>Holds nothing, so one is every copy.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    public override string ToString() => "the app's identity";
}
