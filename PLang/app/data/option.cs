namespace app.data;

/// <summary>
/// An option an action was given, by its step or by a setting: the same binding as the Data it is made over, typed as the
/// action takes it. One that can't be read stops the step: every read of it throws why, and the action's dispatch answers
/// that error whole. One that holds nothing reads as its action's setting for it, else its default. Whoever checks a step
/// and doesn't run it asks with <see cref="Given()"/>, which doesn't stop. An option nobody gave is a plain
/// <see cref="@this{T}"/>, its default in it when it has one, and so is a copy of one.
/// </summary>
public sealed class option<T> : @this<T>
    where T : global::app.type.item.@this, global::app.type.item.ICreate<T>
{
    /// <summary>The option <paramref name="name"/> over <paramref name="given"/>, where it sits: its value, unread, what it
    /// carries and its result, all shared.</summary>
    internal option(@this given, string name) : base(name, default, context: given.Context)
    {
        Path = given.Path;
        Attachment = given.Attachment;
        IsInitialized = given.IsInitialized;
        Take(given);
        _item = given.Item!;
    }

    /// <summary>Keeps why it can't be read, and stops the read with it.</summary>
    public override void Fail(global::app.error.@this error)
    {
        base.Fail(error);
        throw new global::app.error.AppException(error);
    }

    /// <summary>This option as the step gave it, read without stopping: its <c>Success</c> says whether it could be, and its
    /// error why not. Only its own stop is taken; anything else the read throws goes on.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this?> Given()
    {
        try { return await base.Given(); }
        catch (global::app.error.AppException stop) when (ReferenceEquals(stop.Error, Error)) { return this; }
    }
}
