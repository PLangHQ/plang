namespace app.module.db.source.set;

/// <summary>
/// A data source a step set (<c>set data source users/%user.id%</c>), as the frame it holds for keeps it: the parts of its
/// name with the values they had then, and the place the step has in that frame. <paramref name="Source"/> is the data source
/// itself, for as long as the program runs; one that was saved with its frame is found again by its parts.
/// </summary>
internal sealed record @this(IReadOnlyList<string> Part, IReadOnlyList<int> Place, source.@this? Source)
{
    /// <summary>Whether it was said before <paramref name="place"/>, or in the step or the action that stands there.</summary>
    internal bool IsBefore(IReadOnlyList<int> place)
    {
        for (var i = 0; i < Place.Count && i < place.Count; i++)
            if (Place[i] != place[i]) return Place[i] < place[i];
        return true;
    }
}
