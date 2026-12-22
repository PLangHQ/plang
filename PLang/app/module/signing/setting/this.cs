namespace app.module.signing.setting;

/// <summary>
/// The signing module's own settings — <c>%!signing.setting.expiry%</c>: how a signature read live is judged.
/// </summary>
public sealed class @this : global::app.type.item.setting.module.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>Born holding its type — the app's list hands it its own class.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A step's own signing options (a file read's <c>Signature</c>, <c>{"nonce": "ignore"}</c>): born as a
    /// setting is, from its record, as this class — remembering which options it was named with.</summary>
    static @this? global::app.type.item.ICreate<@this>.Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
        => global::app.type.item.setting.@this.Create(raw, data.Context.App.type.list[typeof(@this)], data) as @this;

    /// <summary>A settings class is a type a step never names as a type — kept out of the type names and pages; a slot
    /// that holds it (a file read's <c>Signature</c>) still describes it.</summary>
    public static bool Internal => true;

    /// <summary>How long a signature that arrived in a message (http, a channel, a url's content) is good after it was made
    /// when its signer named no end. One read from a file or from plang's own store gets no such window.</summary>
    [Out, Store] public global::app.type.item.duration.@this Expiry { get; set; } = System.TimeSpan.FromMinutes(5);

    /// <summary>The window of a message whose signer named no end: this setting's expiry; the refusal when it holds none,
    /// since a message is always good for a time.</summary>
    internal global::app.data.@this<global::app.type.item.duration.@this> Window(global::app.actor.context.@this context)
        => Expiry is { } window ? context.Ok<global::app.type.item.duration.@this>(window)
            : context.Error<global::app.type.item.duration.@this>(new global::app.error.@this(
                "a signature that arrived needs the window it is good for (the signing setting's expiry)", "LiveSignatureNeedsWindow", 400));

    /// <summary>What a read does with an arrived signature's nonce — <c>%!signing.setting.nonce%</c>: <c>count</c>, so
    /// the same signed thing arriving twice is a replay; <c>ignore</c>, named by a file read's step for that read alone
    /// (<c>read file 'config.plang', ignore nonce</c>). Its time, hash and signer are checked either way.</summary>
    [Out, Store, global::app.module.Default("count")]
    public global::app.type.item.choice.@this<global::app.module.signing.type.nonce> Nonce { get; set; } = null!;

    /// <summary>The kind of hash a signature binds its value with — <c>%!signing.setting.hash%</c>; keccak256. A
    /// signature carries its own, so one is checked with the kind it was made with, whatever this says now.</summary>
    [Out, Store, global::app.module.Default("keccak256")]
    public global::app.type.item.choice.@this<global::app.module.crypto.type.hash.kind.@this> Hash { get; set; } = null!;

    /// <summary>The signing setting's own row is signed with the hash it saves — never through the stored one, so a
    /// refused signing setting can be set again.</summary>
    internal override global::app.module.crypto.type.hash.kind.@this? Hashed => Hash.Value;
}
