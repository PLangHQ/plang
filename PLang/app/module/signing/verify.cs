using app.module.signing.code;

namespace app.module.signing;

/// <summary>
/// Verifies a signed Data.
/// </summary>
[Action("verify", Cacheable = false)]
public partial class verify : IContext
{
    /// <summary>The signed data to verify — as it is: a failed result signed with its error is verified like any Data.</summary>
    [Whole]
    public partial data.@this? Data { get; init; }

    /// <summary>Required contracts for verification.</summary>
    public partial data.@this<global::app.type.item.list.@this>? Contracts { get; init; }

    /// <summary>The view the data is re-hashed in, named by whoever uses it; none: the one its signature reads it in.</summary>
    internal global::app.View? View { get; init; }

    [Code]
    public partial ISigning Signer { get; }

    public async Task<data.@this<global::app.type.item.@bool.@this>> Start() => await Signer.Verify(this);
}
