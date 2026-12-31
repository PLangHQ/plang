namespace app.module.route.type.address.segment;

/// <summary>One name between the slashes of an address: a word written out (<see cref="word.@this"/>), a value the request
/// gives (<see cref="value.@this"/>), a name with a <c>*</c> in it (<see cref="glob.@this"/>), or <c>**</c>, the folders
/// under it (<see cref="folder.@this"/>). Each says what it takes, and how exact it is.</summary>
internal abstract class @this
{
    /// <summary>How exact it is: the lowest is asked first.</summary>
    internal abstract int Rank { get; }

    /// <summary>Whether it stands for any number of names, none too, and not for one.</summary>
    internal virtual bool IsMany => false;

    /// <summary>Whether it takes <paramref name="name"/>, a name of a request's path; a value adds what it read to
    /// <paramref name="given"/>, born in <paramref name="context"/>.</summary>
    internal abstract bool Takes(string name, List<global::app.data.@this> given, global::app.actor.context.@this context);

    /// <summary>Whether what is bound on it holds for <paramref name="name"/>: a value covers any name there, whatever its
    /// type is.</summary>
    internal abstract bool Covers(string name);

    /// <summary>Whether it takes the same names as <paramref name="other"/>.</summary>
    internal abstract bool IsSame(@this other);

    /// <summary>One number for all that are the same (<see cref="IsSame"/>).</summary>
    internal virtual int Hash => Rank;

    /// <summary>Below 0 when it is more exact than <paramref name="other"/>.</summary>
    internal virtual int CompareTo(@this other) => Rank.CompareTo(other.Rank);
}
