using app.module.crypto.code;
using app.type;

namespace app.module.file;

[Action("save", Cacheable = false)]
public partial class Save : IContext
{
    public partial data.@this<path> Path { get; init; }
    public partial data.@this Value { get; init; }

    /// <summary>How to encrypt what is saved, as <c>encrypt</c> takes it: with a <c>key</c> or a <c>password</c>, and by
    /// which <c>algorithm</c>. Only a <c>.plang</c> file can be encrypted; asked of any other, nothing is saved. None: a
    /// value that came encrypted is encrypted again with the app's default key, and any other is saved as it is.</summary>
    [Sensitive]
    public partial data.@this<global::app.module.crypto.setting.encryption.@this>? Encryption { get; init; }

    public async Task<data.@this<path>> Start()
    {
        var (crypto, missing) = Context.App.Code.Get<ICrypto>();
        if (crypto == null) return data.@this<path>.From(Context.Error(missing!));
        return data.@this<path>.From(await Path.Use(async path =>
        {
            var value = await crypto.Save(Value, Encryption, path);
            if (!value.Success || value.Exits) return value;
            return await path.Save(value, Context);
        }));
    }

    /// <summary>The file it saves is in the build's files, for the steps after it; a path holding a variable
    /// is known only at run.</summary>
    public async Task<data.@this> Build() => Path.HasVariable ? Context.Ok() : await Path.Use(path =>
    {
        path.Add(Context);
        return Task.FromResult(Context.Ok());
    });
}
