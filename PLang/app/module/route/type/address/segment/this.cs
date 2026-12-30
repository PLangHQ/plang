namespace app.module.route.type.address.segment;

/// <summary>One name between the slashes of a route's address: a word written out (<see cref="word.@this"/>), or a value the
/// request gives (<see cref="value.@this"/>). Each says what it takes, and how exact it is.</summary>
internal abstract class @this
{
    /// <summary>How exact it is: the lowest is asked first.</summary>
    internal abstract int Rank { get; }

    /// <summary>Whether it takes <paramref name="name"/>, a name of a request's path; a value adds what it read to
    /// <paramref name="given"/>, born in <paramref name="context"/>.</summary>
    internal abstract bool Takes(string name, List<global::app.data.@this> given, global::app.actor.context.@this context);

    /// <summary>Whether it takes the same names as <paramref name="other"/>.</summary>
    internal abstract bool IsSame(@this other);
}
