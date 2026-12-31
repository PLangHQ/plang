namespace app.module.code;

/// <summary>
/// On a code interface whose providers are always asked for by name (a lock, by the name a setting or a saved key holds):
/// it has no default, so <c>code.setDefault</c> chooses none, and asking without a name answers none.
/// </summary>
[System.AttributeUsage(System.AttributeTargets.Interface, Inherited = false)]
public sealed class NamedAttribute : System.Attribute { }
