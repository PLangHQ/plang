namespace app.type.item.variable.list.system;

/// <summary>A system variable: a name a memory holds nothing for answers it, read in the asker's context, a new Data
/// at each read, never held.</summary>
internal abstract class variable
{
    /// <summary>The variable's name.</summary>
    internal abstract string Called { get; }

    /// <summary>What the variable holds now, as <paramref name="context"/> reads it; a read that fails is that read's
    /// alone.</summary>
    internal abstract System.Threading.Tasks.ValueTask<global::app.data.@this> Read(global::app.actor.context.@this context);
}
