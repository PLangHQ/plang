namespace app.type.item.variable.list.system;

/// <summary>
/// The system's variables under a memory: what a name the memory holds nothing for reads last.
/// <list type="bullet">
///   <item><c>%Now%</c>, <c>%NowUtc%</c>, <c>%GUID%</c>, and the context's own <c>%!app%</c> and <c>%!context%</c>: each
///         its own class, made the first time it is asked for, born with the memory's context, and computed on each
///         read.</item>
///   <item><c>%MyIdentity%</c> and <c>%Identity%</c>: asked (<see cref="Ask"/>), a new Data at each read, never held.</item>
/// </list>
/// So an actor born at any time has them at once and nothing bound to a variable's set runs for them. A name set in the
/// memory shadows its system variable.
/// </summary>
internal sealed class @this
{
    // the memory these are under: its context is the one they are read in (a context born over a memory takes it)
    private readonly global::app.type.item.variable.list.@this _memory;

    internal @this(global::app.type.item.variable.list.@this memory) => _memory = memory;

    private now? _now;
    private nowutc? _nowutc;
    private guid? _guid;
    private app? _app;
    private context? _context;

    /// <summary><c>%Now%</c>.</summary>
    internal now Now => System.Threading.LazyInitializer.EnsureInitialized(ref _now, () => new(_memory));

    /// <summary><c>%NowUtc%</c>.</summary>
    internal nowutc NowUtc => System.Threading.LazyInitializer.EnsureInitialized(ref _nowutc, () => new(_memory));

    /// <summary><c>%GUID%</c>.</summary>
    internal guid Guid => System.Threading.LazyInitializer.EnsureInitialized(ref _guid, () => new(_memory));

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
            : Is(name, app.Called) ? App
            : Is(name, context.Called) ? Context
            : null;

    /// <summary>The system variable <paramref name="name"/> names that is asked, not held: <c>%MyIdentity%</c>, the
    /// System actor's identity; <c>%Identity%</c>, the asker's actor's. Answered in <paramref name="context"/>, the
    /// asker's own, as a new Data at each read; a read that fails is that read's alone. Null for any other name.</summary>
    internal async System.Threading.Tasks.ValueTask<global::app.data.@this?> Ask(string name, global::app.actor.context.@this context)
    {
        var actor = Is(name, global::app.type.item.variable.Reserved.MyIdentity) ? context.App.actor.list.System
            : Is(name, global::app.type.item.variable.Reserved.Identity) ? context.Actor
            : null;
        if (actor == null) return null;
        var asked = await actor.Identity(context);
        return asked.Success ? new global::app.data.@this(name, asked.Peek(), context: context) : context.Error(asked.Error!);
    }

    /// <summary>Every system variable's name, in the order they are read — asking a name makes no variable.</summary>
    internal IEnumerable<string> Names
    {
        get
        {
            yield return now.Called;
            yield return nowutc.Called;
            yield return guid.Called;
            yield return global::app.type.item.variable.Reserved.MyIdentity;
            yield return global::app.type.item.variable.Reserved.Identity;
            yield return app.Called;
            yield return context.Called;
        }
    }

    /// <summary>Every system variable held, in the order they are read, each made as it is reached; the asked ones
    /// (<see cref="Ask"/>) are read only through it.</summary>
    internal IEnumerable<global::app.data.@this> All
    {
        get
        {
            yield return Now;
            yield return NowUtc;
            yield return Guid;
            yield return App;
            yield return Context;
        }
    }

    // whether a name is the variable's, whatever its case, as every variable's name is
    private bool Is(string name, string variable) => global::app.type.item.variable.list.@this.Comparer.Equals(name, variable);
}
