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

    /// <summary>What the signature must assert, one or more.</summary>
    public partial data.@this<global::app.type.item.list.@this>? Contract { get; init; }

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
        if (bearer?.Signature?.First is not { } signature)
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
        return Contract is { IsInitialized: true }
            ? data.@this<global::app.type.item.@bool.@this>.From(await Contract.Use(async asked =>
                await Asserted(signature, asked)))
            : await Asserted(signature, null);
    }

    // whether the signature asserts the contracts asked for; none asked for, one that asserts none passes, and one made
    // when the value was encrypted for the app itself, told by the key it names and never by its word alone
    private async Task<data.@this<global::app.type.item.@bool.@this>> Asserted(global::app.type.item.signature.@this signature,
        global::app.type.item.list.@this? asked)
    {
        if (await signature.Asserts(asked, Context)) return Context.Ok<global::app.type.item.@bool.@this>(true);
        // the word on a saved run says only what the value is, whoever signed it
        if (asked == null && signature.Data.Type?.View != null
            && signature.Contract is { } contract && contract.Text.SequenceEqual([global::app.snapshot.@this.Contract]))
            return Context.Ok<global::app.type.item.@bool.@this>(true);
        if (asked == null && Context.App.Code.Get<global::app.module.key.code.IEncryption>().Item1 is { } keys)
        {
            var known = await keys.IsFor(signature, Context);
            if (!known.Success || (await known.Value())!.Value) return known;
        }
        return Context.Error<global::app.type.item.@bool.@this>(new global::app.error.ActionError("Contract mismatch", "ContractMismatch", 400));
    }
}
