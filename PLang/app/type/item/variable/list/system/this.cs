namespace app.type.item.variable.list.system;

/// <summary>
/// The system's variables under a memory — <c>%Now%</c>, <c>%NowUtc%</c>, <c>%GUID%</c>, <c>%MyIdentity%</c>,
/// <c>%Identity%</c>, and the context's own <c>%!app%</c> and <c>%!context%</c>: what a name the memory holds nothing for
/// reads last. Each is its own class, made the first time it is asked for, born with the memory's context, and computed on
/// each read, so an actor born at any time has them at once and nothing bound to a variable's set runs for them. A name
/// set in the memory shadows its system variable.
/// </summary>
internal sealed class @this
{
    // the memory these are under: its context is the one they are read in (a context born over a memory takes it)
    private readonly global::app.type.item.variable.list.@this _memory;

    internal @this(global::app.type.item.variable.list.@this memory) => _memory = memory;

    private now? _now;
    private nowutc? _nowutc;
    private guid? _guid;
    private myidentity? _myidentity;
    private identity? _identity;
    private app? _app;
    private context? _context;

    /// <summary><c>%Now%</c>.</summary>
    internal now Now => System.Threading.LazyInitializer.EnsureInitialized(ref _now, () => new(_memory));

    /// <summary><c>%NowUtc%</c>.</summary>
    internal nowutc NowUtc => System.Threading.LazyInitializer.EnsureInitialized(ref _nowutc, () => new(_memory));

    /// <summary><c>%GUID%</c>.</summary>
    internal guid Guid => System.Threading.LazyInitializer.EnsureInitialized(ref _guid, () => new(_memory));

    /// <summary><c>%MyIdentity%</c>.</summary>
    internal myidentity MyIdentity => System.Threading.LazyInitializer.EnsureInitialized(ref _myidentity, () => new(_memory));

    /// <summary><c>%Identity%</c>.</summary>
    internal identity Identity => System.Threading.LazyInitializer.EnsureInitialized(ref _identity, () => new(_memory));

    /// <summary><c>%!app%</c>.</summary>
    internal app App => System.Threading.LazyInitializer.EnsureInitialized(ref _app, () => new(_memory));

    /// <summary><c>%!context%</c>.</summary>
    internal context Context => System.Threading.LazyInitializer.EnsureInitialized(ref _context, () => new(_memory));

    /// <summary>The system variable <paramref name="name"/> names, whatever its case, made on its first ask; null for any
    /// other name.</summary>
    internal global::app.data.@this? this[string name]
        => Is(name, now.Called) ? Now
            : Is(name, nowutc.Called) ? NowUtc
            : Is(name, guid.Called) ? Guid
            : Is(name, myidentity.Called) ? MyIdentity
            : Is(name, identity.Called) ? Identity
            : Is(name, app.Called) ? App
            : Is(name, context.Called) ? Context
            : null;

    /// <summary>Every system variable's name, in the order they are read — asking a name makes no variable.</summary>
    internal IEnumerable<string> Names
    {
        get
        {
            yield return now.Called;
            yield return nowutc.Called;
            yield return guid.Called;
            yield return myidentity.Called;
            yield return identity.Called;
            yield return app.Called;
            yield return context.Called;
        }
    }

    /// <summary>Every system variable, in the order they are read — each made as it is reached.</summary>
    internal IEnumerable<global::app.data.@this> All
    {
        get
        {
            yield return Now;
            yield return NowUtc;
            yield return Guid;
            yield return MyIdentity;
            yield return Identity;
            yield return App;
            yield return Context;
        }
    }

    // whether a name is the variable's, whatever its case, as every variable's name is
    private bool Is(string name, string variable) => global::app.type.item.variable.list.@this.Comparer.Equals(name, variable);
}
