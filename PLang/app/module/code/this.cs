using System.Collections.Concurrent;
using app.error;
using app.module.crypto.code;
using app.module.identity.code;
using app.module.signing.code;
using app.module.ui.code;

namespace app.module.code;

/// <summary>
/// Named provider registry. Each provider interface type can have multiple named implementations.
/// First registered becomes default. Thread-safe via ConcurrentDictionary.
/// Generic methods delegate to non-generic — single source of truth for all logic.
/// <para>A sub app's registry is a layer over its maker's: a provider or a default it doesn't hold is its maker's, a
/// provider the maker registered in-process among them. What it registers, and a default it sets, stay its own: the
/// maker's registry is never written through it. Only the bottom registry, the code's, holds what the code ships.</para>
/// </summary>
public sealed partial class @this : IAsyncDisposable
{
    private bool _disposed;

    /// <summary>
    /// The context this registry births its result Data from. The registry is a
    /// system-owned collection, born with the App's system context.
    /// </summary>
    private readonly actor.context.@this Context;

    // The maker's registry this one is a layer over; null at the bottom.
    private readonly @this? _under;

    /// <summary>The registry of <paramref name="context"/>'s app, a layer over <paramref name="under"/> (a sub app's
    /// maker's), or, with none under it, holding what the code ships — each provider made the first time it is asked
    /// for, so an app that asks for none makes none.</summary>
    internal @this(actor.context.@this context, @this? under)
    {
        Context = context;
        _under = under;
        if (under != null) return;
        var table = new table();
        Ship(table);
        _table = table;
    }

    // The registry's table, made at its first use, knowing what the code ships for each interface.
    private sealed class table
    {
        internal readonly ConcurrentDictionary<System.Type, ConcurrentDictionary<string, ICode>> Providers = new();
        // The default's name per interface. A default is selection, and selection is the registry's: one
        // provider can serve several interfaces (Ed25519 is ISigning and IKey), each with its own default.
        internal readonly ConcurrentDictionary<System.Type, string> Defaults = new();
        // The default each interface was born with. Snapshot capture compares the current default against it to
        // tell a user's selection from what a fresh App sets itself.
        internal readonly ConcurrentDictionary<System.Type, string> BuiltIn = new();
        // What the code ships for each interface, made when the interface is first asked for; one provider can be
        // shipped for several (Ed25519), made once.
        internal readonly Dictionary<System.Type, Lazy<ICode>> Shipped = new();

        // The providers of `type`, the one the code ships for it in first: made the first time anything asks for the
        // interface, so it is the first there, the default, whatever is registered after. Null for an interface
        // nothing ships and nothing registered.
        internal ConcurrentDictionary<string, ICode>? Of(System.Type type)
        {
            if (Providers.TryGetValue(type, out var made)) return made;
            if (!Shipped.TryGetValue(type, out var shipped)) return null;
            return Providers.GetOrAdd(type, _ =>
            {
                var provider = shipped.Value;
                provider.IsBuiltIn = true;
                Choose(type, provider);
                // the type's "natural" default name, once — the shipped provider is its default by being first
                if (Defaults.TryGetValue(type, out var name)) BuiltIn.TryAdd(type, name);
                return new ConcurrentDictionary<string, ICode>(StringComparer.OrdinalIgnoreCase) { [provider.Name] = provider };
            });
        }

        // The first provider of `type` is its default; an interface asked for by name alone has none.
        internal void Choose(System.Type type, ICode provider)
        {
            if (type.IsDefined(typeof(NamedAttribute), false)) return;
            Defaults.TryAdd(type, provider.Name);
        }
    }

    // The registry's table: the bottom's made at its birth, holding what the code ships; a layer's made by its first
    // write (a Register, a SetDefault) — until then null, and a read walks to the maker, making nothing.
    private volatile table? _table;
    private readonly object _gate = new();

    // The table a write goes into: a layer's made on its first write.
    private table Table
    {
        get
        {
            if (_table is { } table) return table;
            lock (_gate) return _table ??= new table();
        }
    }

    /// <summary>
    /// Disposes every registered provider instance (IAsyncDisposable preferred,
    /// IDisposable fallback). Same projection as <see cref="All"/>.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        // a registry never used made no provider, so it has none to dispose
        if (_table is not { } table) return;
        foreach (var provider in table.Providers.Values.SelectMany(p => p.Values))
        {
            if (provider is IAsyncDisposable asyncProv)
                await asyncProv.DisposeAsync();
            else if (provider is IDisposable disposableProv)
                disposableProv.Dispose();
        }
    }

    // --- Generic convenience methods (delegate to non-generic) ---

    /// <summary>
    /// Registers a named provider. First registered for a type becomes default.
    /// </summary>
    public data.@this Register<T>(T provider) where T : class, ICode
        => Register(typeof(T), provider);

    /// <summary>
    /// Gets a provider by name, or the default if name is null/empty.
    /// Returns typed Data&lt;T&gt; with error if not found.
    /// </summary>
    // A code provider is a CLR capability, never a PLang value — it rides in a BARE Data
    // (no generic T → satisfies where T:item) with the provider in .Value. Callers read
    // .Success/.Value (cast to the provider type).
    // A provider is engine plumbing — rung-3, NEVER a plang value, so it never
    // rides a Data (no clr-carrier round-trip, no Peek to unwrap). The typed
    // provider comes back directly beside a typed error.
    public (T? Provider, global::app.error.@this? Error) Get<T>(string? name = null) where T : class, ICode
    {
        if (!string.IsNullOrEmpty(name))
            return Find(typeof(T), name) is T provider ? (provider, null)
                : (null, new ActionError($"Provider '{name}' not found for {typeof(T).Name}", "ProviderNotFound", 404));

        if (Default(typeof(T)) is T chosen) return (chosen, null);
        return (null, List(typeof(T)).Count == 0
            ? new ActionError($"No {typeof(T).Name} provider registered", "ProviderNotFound", 404)
            : new ActionError($"No default {typeof(T).Name} provider registered", "ProviderNotFound", 404));
    }

    // The provider of providerType named name: this registry's, else its maker's; null when neither holds one.
    private ICode? Find(System.Type providerType, string name)
        => _table?.Of(providerType) is { } typeDict && typeDict.TryGetValue(name, out var provider) ? provider
            : _under?.Find(providerType, name);

    // The default provider of providerType: the one this registry set, else its maker's; null when there is none.
    private ICode? Default(System.Type providerType)
    {
        var table = _table;
        table?.Of(providerType);
        return table != null && table.Defaults.TryGetValue(providerType, out var name) ? Find(providerType, name) : _under?.Default(providerType);
    }

    /// <summary>
    /// Gets the default, or the provided fallback if none registered.
    /// </summary>
    public T GetOrDefault<T>(T defaultProvider) where T : class, ICode
        => Get<T>().Provider ?? defaultProvider;

    /// <summary>
    /// Removes a provider by name. Cannot remove the default.
    /// </summary>
    public data.@this Remove<T>(string name) where T : class, ICode
        => Remove(typeof(T), name);

    /// <summary>
    /// Sets a named provider as the default for its type.
    /// </summary>
    public data.@this SetDefault<T>(string name) where T : class, ICode
        => SetDefault(typeof(T), name);

    /// <summary>
    /// Lists all providers for a specific type.
    /// </summary>
    public IReadOnlyList<T> List<T>() where T : class, ICode
        => List(typeof(T)).Cast<T>().ToList();

    /// <summary>
    /// Lists all providers across all types — every one the code ships among them, so each is made; a layer's own, then
    /// each of its maker's that it doesn't hold one of the same name of.
    /// </summary>
    public IReadOnlyList<ICode> List()
    {
        var result = new List<ICode>();
        if (_table is { } table)
        {
            foreach (var type in table.Shipped.Keys) table.Of(type);
            foreach (var typeDict in table.Providers.Values)
                result.AddRange(typeDict.Values);
        }
        if (_under != null)
            result.AddRange(_under.List().Where(provider => !result.Any(registered => registered.Name.Equals(provider.Name, StringComparison.OrdinalIgnoreCase))));
        return result;
    }

    /// <summary>
    /// Iterates the provider instances made so far, across all types: one the code ships and nothing asked for is
    /// none of them. Used for disposal and inspection.
    /// </summary>
    public IEnumerable<ICode> All() => (_table?.Providers.Values ?? [])
        .SelectMany(dict => dict.Values);

    /// <summary>
    /// Checks if any provider is registered for the given type.
    /// </summary>
    /// <remarks>Answered from what the code ships and what was made, making nothing.</remarks>
    public bool Has<T>() where T : class, ICode
        => _table is { } table && (table.Shipped.ContainsKey(typeof(T)) || table.Providers.TryGetValue(typeof(T), out var typeDict) && !typeDict.IsEmpty)
            || _under?.Has<T>() == true;

    // --- Non-generic methods (single source of truth) ---

    /// <summary>
    /// Registers a provider by runtime-resolved type. First registered for a type becomes default.
    /// </summary>
    public data.@this Register(System.Type providerType, ICode provider)
        // A provider is engine plumbing, never a plang value — the registration
        // just succeeds. Returning the provider as the value would wrap a CLR
        // service in a Data (a throwaway clr); the value is never read. It is held under the interface it provides,
        // the kind a snapshot names it by: a class (a Register<T> whose T was inferred from the provider) is refused.
        => !providerType.IsInterface
            ? Context.Error(new ActionError($"Provider '{provider.Name}' is registered by its class {providerType.Name}: register it by " +
                "the interface it provides (Register<IIdentity>(provider))", "ProviderNotByInterface", 400))
            : Put(Table, providerType, provider) ? Context.Ok()
            : Context.Error(new ActionError($"Provider '{provider.Name}' already registered for {providerType.Name}", "ProviderExists", 409));

    // Registers provider for providerType in table; the first for a type becomes its default — a layer's first only
    // where its maker has none. False when a provider of its name is already there.
    private bool Put(table table, System.Type providerType, ICode provider)
    {
        // a name names one provider as this registry sees it, its maker's among them
        if (_under?.Find(providerType, provider.Name) != null) return false;
        var typeDict = table.Of(providerType)
            ?? table.Providers.GetOrAdd(providerType, _ => new ConcurrentDictionary<string, ICode>(StringComparer.OrdinalIgnoreCase));
        if (!typeDict.TryAdd(provider.Name, provider)) return false;
        if (_under?.Default(providerType) == null) table.Choose(providerType, provider);
        return true;
    }

    /// <summary>
    /// Lists all providers registered for a runtime-resolved type (typed C# access): a layer's own, then each of its
    /// maker's that it doesn't hold one of the same name of.
    /// </summary>
    public IReadOnlyList<ICode> List(System.Type providerType)
    {
        var providers = _table?.Of(providerType) is { } typeDict ? typeDict.Values.ToList() : new List<ICode>();
        if (_under != null)
            providers.AddRange(_under.List(providerType).Where(provider => !providers.Any(registered => registered.Name.Equals(provider.Name, StringComparison.OrdinalIgnoreCase))));
        return providers;
    }

    /// <summary>
    /// Removes a named provider by runtime-resolved type. Cannot remove the default.
    /// </summary>
    public data.@this Remove(System.Type providerType, string name)
    {
        if (string.IsNullOrEmpty(name))
            return Context.Error(new ActionError("Provider name is required", "ValidationError", 400));

        if (Default(providerType) is { } @default && string.Equals(@default.Name, name, StringComparison.OrdinalIgnoreCase))
            return Context.Error(new ActionError($"Cannot remove default provider '{name}'. Set another as default first.", "CannotRemoveDefault", 400));

        // a layer removes only its own: its maker's providers are never written through it
        if (_table?.Of(providerType) is not { } typeDict || !typeDict.ContainsKey(name))
            return Context.Error(new ActionError(Find(providerType, name) == null
                ? $"Provider '{name}' not found"
                : $"Provider '{name}' is the app's maker's: an app removes only a provider it registered itself", "ProviderNotFound", 404));

        typeDict.TryRemove(name, out _);
        return Context.Ok();
    }

    /// <summary>
    /// Sets a named provider as default by runtime-resolved type.
    /// </summary>
    public data.@this SetDefault(System.Type providerType, string name)
    {
        if (string.IsNullOrEmpty(name))
            return Context.Error(new ActionError("Provider name is required", "ValidationError", 400));

        if (providerType.IsDefined(typeof(NamedAttribute), false))
            return Context.Error(new ActionError($"A {new kind.@this(providerType).Value} is asked for by its name, so there is no default to set",
                "ProviderHasNoDefault", 400));

        // a provider its maker holds may be a layer's default too; the default is set in this registry alone
        if (Find(providerType, name) is not { } newDefault)
            return Context.Error(new ActionError($"Provider '{name}' not found", "ProviderNotFound", 404));

        // One slot per interface — the provider's other interfaces keep their own default.
        Table.Defaults[providerType] = newDefault.Name;
        return Context.Ok();
    }

    // What the code ships for each interface, into the table as it is made — each provider made the first time its
    // interface is asked for. Each module owns its default provider — this is the single registration point. Every
    // built-in is stamped so the snapshot capture skips them: a fresh App's registry holds the same set, so they don't
    // ride along in the payload.
    private void Ship(table table)
    {
        var ed25519 = new Lazy<ICode>(() => new Ed25519());
        Ship<ISigning>(table, ed25519);
        Ship<IKey>(table, ed25519);
        Ship<IIdentity>(table, new(() => new global::app.module.identity.code.Default()));
        Ship<global::app.module.permission.code.IPermission>(table, new(() => new global::app.module.permission.code.Default()));
        Ship<ICrypto>(table, new(() => new global::app.module.crypto.code.Default()));
        Ship<ILock>(table, new(() => new None()));
        Ship<global::app.module.key.code.IEncryption>(table, new(() => new global::app.module.key.code.Default()));
        Ship<global::app.module.math.code.IMath>(table, new(() => new global::app.module.math.code.Default()));
        Ship<global::app.module.http.code.IHttp>(table, new(() => new global::app.module.http.code.Default()));
        Ship<global::app.module.webserver.code.IWebserver>(table, new(() => new global::app.module.webserver.code.Kestrel()));
        Ship<global::app.module.archive.code.IArchive>(table, new(() => new global::app.module.archive.code.Default()));
        Ship<global::app.module.terminal.code.ITerminal>(table, new(() => new global::app.module.terminal.code.Default()));
        Ship<global::app.module.browser.code.IBrowser>(table, new(() => new global::app.module.browser.code.Chromium()));
        // the screen: on Windows a window that shows frames; on Linux (PlangOS) the display that makes them
        Ship<global::app.module.screen.code.IScreen>(table, new(() => OperatingSystem.IsWindows()
            ? new global::app.module.screen.code.Default()
            : new global::app.module.screen.code.Wayland()));
        Ship<global::app.module.condition.code.IEvaluator>(table, new(() => new global::app.module.condition.code.Default()));
        Ship<global::app.module.assert.code.IAssert>(table, new(() => new global::app.module.assert.code.Default()));
        Ship<ITemplate>(table, new(() => new global::app.module.ui.code.Fluid()));
        Ship<global::app.module.llm.code.ILlm>(table, new(() => new global::app.module.llm.code.OpenAi()));
        Ship<global::app.module.llm.code.IAnswer>(table, new(() => new global::app.module.llm.code.Live()));
        Ship<global::app.module.llm.code.IDecider>(table, new(() => new global::app.module.llm.code.TypeSafe()));
        Ship<global::app.module.build.code.IBuilder>(table, new(() => new global::app.module.build.code.Default()));
        Ship<global::app.data.code.IGrep>(table, new(() => new global::app.data.code.Default()));
        Ship<global::app.store.code.IStore>(table, new(() => new global::app.store.code.Sqlite()));
        Ship<global::app.module.db.code.IDatabase>(table, new(() => new global::app.module.db.code.Sqlite(Context)));
    }

    private void Ship<T>(table table, Lazy<ICode> provider) where T : class, ICode => table.Shipped[typeof(T)] = provider;
}
