namespace app.error;

/// <summary>
/// The answer when a step reads a variable that isn't there: it was never set, or its path reaches nothing.
/// </summary>
public class VariableNotFound : Error
{
    /// <summary>The variable, without its % signs.</summary>
    internal string Name { get; }

    /// <summary>Nothing is known under <paramref name="name"/>.</summary>
    public VariableNotFound(string name)
        : base($"Variable %{name}% is not set, or is not reachable in the current context. "
             + "Check that it was assigned before this point, or that the dot-path navigation matches the value's actual shape.",
               "VariableNotFound", 404)
    {
        Name = name;
        // a `!` name is plang's to set, never the program's
        FixSuggestion = name.StartsWith('!') ? null
            : $"If %{name}% may be missing here, give it a value first (`set default %{name}% to empty`), "
              + $"or ask whether it is there (`if variable %{name}% exists, …`).";
    }

    /// <summary>The path <paramref name="name"/> broke on the way: <paramref name="reached"/> is the deepest part that
    /// answered, a <paramref name="type"/>, and <paramref name="hop"/> the step that answered nothing on it.</summary>
    public VariableNotFound(string name, string reached, string type, string hop)
        : base($"Variable %{name}% is not set: navigated as far as '{reached}' "
             + $"(a {type}), but '.{hop}' resolved to nothing on it. "
             + "Check the dot-path matches the value's actual shape.",
               "VariableNotFound", 404)
        => Name = name;
}
