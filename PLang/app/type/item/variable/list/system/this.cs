namespace app.type.item.variable.list.system;

/// <summary>
/// The system's variables under a memory: what a name the memory holds nothing for reads last. <c>%Now%</c>,
/// <c>%NowUtc%</c>, <c>%GUID%</c>, <c>%MyIdentity%</c>, <c>%Identity%</c>, <c>%!app%</c> and <c>%!context%</c>, each its own
/// class (<see cref="variable"/>), asked through one door (<see cref="Ask"/>) in the asker's context, a new Data at each
/// read, never held. So an actor born at any time has them at once and nothing bound to a variable's set runs for them.
/// A name set in the memory shadows its system variable.
/// </summary>
internal sealed class @this
{
    // every system variable, in the order they are read, made on the first ask
    private variable[]? _variable;

    private variable[] Variable => System.Threading.LazyInitializer.EnsureInitialized(ref _variable,
        () => [new now(), new nowutc(), new guid(), new myidentity(), new identity(), new app(), new context()]);

    /// <summary>What the system variable <paramref name="name"/> names (whatever its case) holds now, read in
    /// <paramref name="context"/>; null for any other name.</summary>
    internal System.Threading.Tasks.ValueTask<global::app.data.@this>? Ask(string name, global::app.actor.context.@this context)
        => Variable.FirstOrDefault(variable => global::app.type.item.variable.list.@this.Comparer.Equals(name, variable.Called))
            ?.Read(context);

    /// <summary>Every system variable's name, in the order they are read; naming one reads none.</summary>
    internal IEnumerable<string> Names => Variable.Select(variable => variable.Called);
}
