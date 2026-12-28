namespace app.module.signing;

/// <summary>
/// Verifies a signed Data: that it holds a signature — checked by the read that brought it, and dropped by any change
/// to it — that the signature is not past its end now, and the contracts asked for. A value that is a signature itself
/// (<c>%signed!signature%</c>, kept) is checked here, for the Data under it.
/// </summary>
[Action("verify", Cacheable = false)]
public partial class verify : IContext
{
    /// <summary>The signed data to verify — as it is: a failed result signed with its error is verified like any Data.</summary>
    [Whole]
    public partial data.@this? Data { get; init; }

    /// <summary>Required contracts for verification.</summary>
    public partial data.@this<global::app.type.item.list.@this>? Contracts { get; init; }

    public async Task<data.@this<global::app.type.item.@bool.@this>> Start()
    {
        // what the step gives, as it is now: a %variable% is the signed Data it holds, holding its layer
        var bearer = Data == null ? null : await Data.Follow(Context);
        // verifying uses the value, so it opens it: a file just read holds the signature it arrived in once it is opened
        var value = bearer == null ? null : await bearer.Value();
        // one that can't be read answers its own error, signed or not; a failed result that was signed has nothing unread
        if (bearer is { Success: false } && (bearer.Signature == null || !bearer.Peek().IsFinal)) return Context.Error<global::app.type.item.@bool.@this>(bearer.Error!);
        // a value that is a signature is what is verified, never the signature of what it stands in
        if (value is global::app.type.item.signature.@this kept)
            return await kept.Check(Context) is { } refused ? Context.Error<global::app.type.item.@bool.@this>(refused) : await Asked(kept);
        if (bearer?.Signature is not { } signature)
            return Context.Error<global::app.type.item.@bool.@this>(new global::app.error.ActionError("Data has no signature", "NoSignature", 400));
        // its window is a live fact, asked now
        if ((await signature.Expired(Context)).Value)
            return Context.Error<global::app.type.item.@bool.@this>(new global::app.error.ActionError("Signature has expired", "Expired", 400));
        return await Asked(signature);
    }

    // whether the signature asserts the contracts the step asks for
    private async Task<data.@this<global::app.type.item.@bool.@this>> Asked(global::app.type.item.signature.@this signature)
    {
        // the contracts asked for are read whole: ones that don't read fail the verify with their own error, never
        // checked as if none were asked for
        return Contracts is { IsInitialized: true }
            ? data.@this<global::app.type.item.@bool.@this>.From(await Contracts.Use(async asked =>
                await Asserted(signature, asked)))
            : await Asserted(signature, null);
    }

    // whether the signature asserts the contracts asked for (none: it passes)
    private async Task<data.@this<global::app.type.item.@bool.@this>> Asserted(global::app.type.item.signature.@this signature,
        global::app.type.item.list.@this? asked)
        => await signature.Asserts(asked, Context)
            ? Context.Ok<global::app.type.item.@bool.@this>(true)
            : Context.Error<global::app.type.item.@bool.@this>(new global::app.error.ActionError("Contract mismatch", "ContractMismatch", 400));
}
