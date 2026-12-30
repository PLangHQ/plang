using app.type;

namespace app.module.file;

[Action("save", Cacheable = false)]
public partial class Save : IContext
{
    public partial data.@this<path> Path { get; init; }
    public partial data.@this Value { get; init; }

    /// <summary>How to encrypt what is saved, as <c>encrypt</c> takes it: with a <c>key</c> or a <c>password</c>, and by
    /// which <c>algorithm</c>. A save doesn't encrypt yet: a step that asks for it stops, and nothing is saved.</summary>
    [Sensitive]
    public partial data.@this<global::app.module.crypto.setting.encryption.@this>? Encryption { get; init; }

    public async Task<data.@this<path>> Start()
    {
        if (Encryption is { IsInitialized: true })
            return Context.Error<path>(new global::app.error.ActionError(
                "A save can't encrypt yet, so nothing was saved: encrypt the value first, then save it.", "SaveEncryption", 400));
        return data.@this<path>.From(await Path.Use(async path => (data.@this)await path.Save(Value, Context)));
    }

    /// <summary>The file it saves is in the build's files, for the steps after it; a path holding a variable
    /// is known only at run.</summary>
    public async Task<data.@this> Build() => Path.HasVariable ? Context.Ok() : await Path.Use(path =>
    {
        path.Add(Context);
        return Task.FromResult(Context.Ok());
    });
}
