using app.module.permission.code;

namespace app.module.permission;

/// <summary>
/// Whether this app may act on a path: ok, or PermissionDenied naming the path and the verb. The gate asks it before every
/// path verb its kind's own rules don't allow; a step may ask it too, before it acts.
/// </summary>
[Action("check", Cacheable = false)]
public partial class check : IContext
{
    /// <summary>The path asked about.</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.path.@this> Path { get; init; }

    /// <summary>What is asked to be done to it.</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.choice.@this<global::app.type.item.path.verb>> Verb { get; init; }

    [Code]
    public partial IPermission Permission { get; }

    /// <summary>What verifies each permission's signature.</summary>
    [Code]
    public partial global::app.module.signing.code.ISigning Signer { get; }

    /// <summary>The provider's answer, whole.</summary>
    public async Task<data.@this> Start() => await Permission.Check(this);
}
