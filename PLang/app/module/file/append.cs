using app.type;

namespace app.module.file;

[Action("append", Cacheable = false)]
public partial class Append : IContext
{
    public partial data.@this<path> Path { get; init; }
    public partial data.@this Value { get; init; }
    /// <summary>What is written right before the value; none, nothing is.</summary>
    [global::app.Attributes.Implied]
    public partial data.@this<global::app.type.item.text.@this>? Prefix { get; init; }
    /// <summary>What is written right after the value, a line break for a line; none, nothing is.</summary>
    [global::app.Attributes.Implied]
    public partial data.@this<global::app.type.item.text.@this>? Postfix { get; init; }

    public async Task<data.@this<path>> Start() => data.@this<path>.From(
        await Path.Use(async path => (data.@this)await path.Append(this, Context)));

    /// <summary>The file it adds to is in the build's files, for the steps after it; a path holding a variable
    /// is known only at run.</summary>
    public async Task<data.@this> Build() => Path.HasVariable ? Context.Ok() : await Path.Use(path =>
    {
        path.Add(Context);
        return Task.FromResult(Context.Ok());
    });

    /// <summary>What is added, handed to <paramref name="then"/> as one text: the value between the prefix and the
    /// postfix. <paramref name="value"/> is the value as it is written; bytes that are no text are refused, and a secret in
    /// the prefix or the postfix stops the step.</summary>
    internal async Task<data.@this> Added(byte[] value, Func<string, Task<data.@this>> then)
    {
        string text;
        try { text = new System.Text.UTF8Encoding(false, throwOnInvalidBytes: true).GetString(value); }
        catch (System.Text.DecoderFallbackException)
        {
            return Context.Error(new global::app.error.@this(
                "What is to be added is bytes that are no text, and only text can be added: save it to a file of its own",
                "BytesNotAppended", 400));
        }
        var prefix = Prefix is { IsInitialized: true } ? await global::app.View.Use.Text(Prefix, Context) : null;
        var postfix = Postfix is { IsInitialized: true } ? await global::app.View.Use.Text(Postfix, Context) : null;
        return await then(prefix + text + postfix);
    }
}
