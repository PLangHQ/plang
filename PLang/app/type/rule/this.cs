namespace app.type.rule;

/// <summary>A rule of a schema, one class for each of the words a schema writes. It lives under the type it is
/// about.</summary>
internal abstract class @this
{
    /// <summary>The word a schema writes it with (<c>required</c>).</summary>
    internal abstract string Word { get; }

    /// <summary>Tells <paramref name="problem"/> of each field that breaks this rule: <paramref name="sent"/> is the dict
    /// as it came, <paramref name="made"/> what was made of it, and <paramref name="refused"/> the fields already told
    /// of. <paramref name="place"/> says where a field stands from the root.</summary>
    internal abstract void Check(item.dict.@this sent, item.dict.@this made, IReadOnlySet<string> refused,
        System.Func<string, string> place, global::app.error.validation.list.@this problem);
}
