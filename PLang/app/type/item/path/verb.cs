namespace app.type.item.path;

/// <summary>
/// What a path is asked to do: read it, write it, delete it, or run it as code. The gate judges one verb per ask, an
/// access holds the set it allows, and a refusal names the one it refused. Execute is its own: a read never covers it
/// (as Unix's r/w/x).
/// </summary>
[global::app.Attributes.PlangType("verb"), global::app.Attributes.Choice]
public enum verb
{
    read,
    write,
    delete,
    execute,
}
