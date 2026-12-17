using app.module;
using app.module.identity;

using app.module.code;

namespace app.module.identity.code;

/// <summary>
/// Provider interface for identity management.
/// Default: Default (DataSource-backed Ed25519 key pairs).
/// PLang developers can swap for cloud KMS, hardware tokens, etc.
/// </summary>
public interface IIdentity : ICode
{
    /// <summary>Gets an identity by name, or the default if name is null.</summary>
    Task<data.@this<Identity>> Get(Get action);

    /// <summary>Creates a new identity with a generated key pair.</summary>
    Task<data.@this<Identity>> Create(Create action);

    /// <summary>Archives an identity: it no longer signs, and is still the app's. Cannot archive the default.</summary>
    Task<data.@this<Identity>> Archive(Archive action);

    /// <summary>Restores a previously archived identity.</summary>
    Task<data.@this<Identity>> Unarchive(Unarchive action);

    /// <summary>Switches the default identity. Cannot set an archived identity as default.</summary>
    Task<data.@this<Identity>> SetDefault(SetDefault action);

    /// <summary>Renames an identity.</summary>
    Task<data.@this<Identity>> Rename(Rename action);

    /// <summary>The app's identities: those in use, the first the one it signs as, the archived ones inside.</summary>
    Task<data.@this<global::app.module.identity.type.list>> List(global::app.actor.context.@this context);

    /// <summary>Exports the full identity including sensitive fields.</summary>
    Task<data.@this<Identity>> Export(Export action);

    /// <summary>The identity the app signs as: the first in use, made on a first run.</summary>
    Task<data.@this<Identity>> Default(global::app.actor.context.@this context);

    /// <summary>The private key of <paramref name="identity"/>, from the row it is kept in; an error naming the identity
    /// when there is none.</summary>
    Task<data.@this<global::app.type.item.text.@this>> Key(Identity identity, global::app.actor.context.@this context);
}
