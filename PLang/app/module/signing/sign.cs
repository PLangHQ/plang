namespace app.module.signing;

/// <summary>
/// Signs data as the app's identity, its System's: the identity signs, with its own key.
/// </summary>
[Action("sign", Cacheable = false)]
public partial class sign : IContext
{
    /// <summary>The data to sign — as it is: a failed result is signed with its error, like any Data.</summary>
    [IsInitiated, Whole]
    public partial data.@this? Data { get; init; }

    /// <summary>What the signature asserts, one or more; none unless the step says.</summary>
    public partial data.@this<global::app.type.item.list.@this>? Contract { get; init; }

    /// <summary>Optional TTL. If set, signature.Expires = Created + this duration.
    /// Wire form is ISO 8601 (e.g. <c>"PT5M"</c>) via the global TimeSpan converter.</summary>
    public partial data.@this<global::app.type.item.duration.@this>? Expires { get; init; }

    /// <summary>Signs as the identity the app signs as now, in the view the data's own type is written in (a snapshot's),
    /// else what crosses to others: over whoever else signed the data, and in place of its own on top. A run's first
    /// signature stays, whoever made it. Over a run that was
    /// changed here it says that it is the app's, since the goal that signs it vouches for the change.</summary>
    public async Task<data.@this> Start()
    {
        // a step that signs a value uses it, so it opens whatever it is given, unlike a send, which passes on what nobody has
        // read as it came: a value still held as it arrived (a step's literal, a read not yet parsed) is signed as the
        // value it stands for, the form every later read of it holds
        await Data!.Value();
        var signed = await (await Context.App.actor.list.System.Identity(Context))
            .Use(identity => identity.Sign(Data!, null, Expires, Contract, Context, over: signatures => signatures.Without(identity),
                asserted: value => value is global::app.snapshot.@this { Asserted: { } asserted } ? [asserted] : null));
        if (signed.Signature is not { } signatures) return signed;
        if (global::app.type.item.signature.list.@this.Refusal(signatures.All.Length) is { } refused) return Context.Error(refused);
        // asked of what was signed: a contract that is a variable may read as another the next time
        if (Contract is not { IsInitialized: true } || signatures.Top.Contract is not { } contract) return signed;
        foreach (var word in new[] { global::app.module.crypto.type.encryption.@this.Contract, global::app.snapshot.@this.Contract })
            if (contract.Begins(word))
                return Context.Error(new global::app.error.@this(
                    $"A contract that begins with '{word}' is plang's own word for what the app itself encrypted or saved: nothing was signed.",
                    "ContractReserved", 400));
        return signed;
    }
}
