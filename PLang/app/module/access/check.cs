using app.module.access.code;

namespace app.module.access;

/// <summary>
/// Whether this app may act on a path: ok, or PermissionDenied naming the path and the verb. The gate asks it before every
/// path verb outside the app's own folder; a step may ask it too, before it acts.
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
    public partial IAccess Access { get; }

    /// <summary>The provider's answer, whole.</summary>
    public async Task<data.@this> Start() => await Access.Check(Path, Verb, Context);
}
