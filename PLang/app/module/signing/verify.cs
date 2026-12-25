namespace app.module.signing;

/// <summary>
/// Verifies a signed Data: that it holds a signature — checked by the read that brought it, and dropped by any change
/// to it — that the signature is not past its end now, and the contracts asked for.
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
        if (bearer?.Signature is not { } signature)
            return Context.Error<global::app.type.item.@bool.@this>(new global::app.error.ActionError("Data has no signature", "NoSignature", 400));
        // its window is a live fact, asked now
        if ((await signature.Expired(Context)).Value)
            return Context.Error<global::app.type.item.@bool.@this>(new global::app.error.ActionError("Signature has expired", "Expired", 400));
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
