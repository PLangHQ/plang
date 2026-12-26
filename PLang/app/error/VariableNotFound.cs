namespace app.error;

/// <summary>
/// The answer when a step reads a variable that isn't there: it was never set, or its path reaches nothing.
/// </summary>
public class VariableNotFound : Error
{
    /// <summary>Nothing is known under <paramref name="name"/>, a variable without its % signs.</summary>
    public VariableNotFound(string name)
        : base($"Variable %{name}% is not set, or is not reachable in the current context. "
             + "Check that it was assigned before this point, or that the dot-path navigation matches the value's actual shape.",
               "VariableNotFound", 404)
        // a `!` name is plang's to set, never the program's
        => FixSuggestion = name.StartsWith('!') ? null
            : $"If %{name}% may be missing here, give it a value to start from (`set default %{name}% = 0`, `= []` or `to empty`, "
              + $"whichever fits), or ask whether it is there (`if variable %{name}% exists, …`).";

    /// <summary>What <paramref name="variable"/> reads isn't there: <paramref name="reached"/> is the deepest part that
    /// answered, a <paramref name="type"/> (null when it is empty), and <paramref name="hop"/> what it doesn't have.
    /// Says the ways out, but for a name of plang's own, which is never the program's to set. A value that has only the
    /// fields its schema says gets one there, <paramref name="says"/> (null for any other value), and by no write
    /// (<paramref name="isWrite"/>).</summary>
    internal VariableNotFound(global::app.type.item.variable.@this variable, string reached, string? type, string hop,
        string? says = null, bool isWrite = false)
        : base($"%{variable.Name}% isn't there: %{reached}% " + (type == null ? "is empty." : $"(a {type}) has no '{hop}'.")
             + (variable.Name.StartsWith('!') ? "" : isWrite && says != null ? $" Add it to {says}."
                : $" If it may be missing, ask first (`if variable %{variable.Name}% exists, …`), "
                  + (says != null ? $"or add it to {says}."
                     : $"give it a value to start from (`set default %{variable.Name}% to empty`), or say what %{reached}% has in a schema.")),
               "VariableNotFound", 404) { }
}
