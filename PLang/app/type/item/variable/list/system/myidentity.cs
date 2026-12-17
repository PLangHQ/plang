namespace app.type.item.variable.list.system;

/// <summary><c>%MyIdentity%</c>: the app's own identity, by reference (the System's), whoever asks; a variable set from it
/// holds the reference, so it is the identity the app signs as at each use.</summary>
internal sealed class myidentity(global::app.type.item.variable.list.@this memory)
    : global::app.data.DynamicData(Called, context => context.Ok(context.App.actor.list.System.Identity), memory.Context)
{
    /// <summary>The variable's name.</summary>
    internal const string Called = "MyIdentity";
}
