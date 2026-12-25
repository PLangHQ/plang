namespace app.type.rule;

/// <summary>A rule of a schema, one class for each of the words a schema writes. It lives under the type it is
/// about.</summary>
internal abstract class @this
{
    /// <summary>The word a schema writes it with (<c>required</c>).</summary>
    internal abstract string Word { get; }
}
