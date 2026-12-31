namespace app.goal.setup;

/// <summary>Who keeps which steps of a setup have run: a mark for each.</summary>
internal interface IMark
{
    /// <summary>Whether <paramref name="step"/>, which <paramref name="key"/> names, is marked.</summary>
    Task<data.@this> Has(Step step, string key);

    /// <summary>Marks <paramref name="step"/>, which <paramref name="key"/> names: it has run. When it
    /// <paramref name="isMarked"/> its work was done in a database, which has saved a mark with it.</summary>
    Task<data.@this> Add(Step step, string key, bool isMarked);
}
