namespace app.error;

/// <summary>
/// The gate's refusal of a place in an app's stores — any app's, where its identities' keys are kept. No permission gives
/// one, so it has nothing to ask: a request for it answers the refusal as it stands. It keeps the key PermissionDenied, so
/// <c>on error key 'PermissionDenied'</c> catches it as any refusal.
/// </summary>
public sealed class StoreDenied : PermissionDenied
{
    /// <summary>The gate's refusal to <paramref name="verb"/> <paramref name="path"/>, which is in an app's stores.</summary>
    public StoreDenied(global::app.type.item.path.@this path, global::app.type.item.path.verb verb)
        : base(path, verb, $"Permission denied: {verb} {path.Absolute}: it is in an app's stores, which no permission gives")
    {
    }

    /// <summary>Nothing to ask: the refusal answers itself.</summary>
    internal override System.Threading.Tasks.Task<global::app.data.@this> Request(
        global::app.module.permission.code.IPermission permission, global::app.actor.context.@this context)
        => System.Threading.Tasks.Task.FromResult(context.Error(this));
}
