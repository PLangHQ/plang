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
    /// Says the <paramref name="way"/> out, but for a name of plang's own, which is never the program's to set, and the
    /// fields a schema says it has (<paramref name="field"/>): never the names a plain dict holds, which may be what somebody
    /// sent.</summary>
    internal VariableNotFound(global::app.type.item.variable.@this variable, string reached, string? type, string hop, Way way,
        global::app.type.property.list.@this? field = null)
        : base($"%{variable.Name}% isn't there: %{reached}% " + (type == null ? "is empty."
                 : $"(a {type}{(field == null ? "" : $": {Listed(field)}")}) has no '{hop}'.")
             + (variable.Name.StartsWith('!') ? "" : " " + way.Text(variable.Name, reached)), "VariableNotFound", 404) { }

    // How many fields an error lists.
    private const int Most = 20;

    private static string Listed(global::app.type.property.list.@this field)
        => string.Join(", ", field.Take(Most).Select(one => one.Name)) + (field.Count > Most ? $", and {field.Count - Most} more" : "");

    /// <summary>What a program can do about a name that isn't there, each only where it works: any may be asked for first; a
    /// value <paramref name="Takes"/> one that is written, a dict's or an empty one's; <paramref name="IsDict"/>, a schema
    /// can say it. A value that has only the fields its schema says gets one there, in <paramref name="Says"/>, and by no
    /// write (<paramref name="IsWrite"/>).</summary>
    internal readonly record struct Way(bool Takes, bool IsDict, string? Says, bool IsWrite)
    {
        internal string Text(string name, string reached)
        {
            if (IsWrite && Says != null) return $"Add it to {Says}.";
            var ask = $"If it may be missing, ask first (`if variable %{name}% exists, …`)";
            if (Says != null) return $"{ask}, or add it to {Says}.";
            var set = $"give it a value to start from (`set default %{name}% to empty`)";
            return IsDict ? $"{ask}, {set}, or say what %{reached}% has in a schema." : Takes ? $"{ask}, or {set}." : $"{ask}.";
        }
    }
}
