namespace app.goal.setup;

/// <summary>Who keeps which steps of a setup have run: a mark for each.</summary>
public interface IMark
{
    /// <summary>Whether <paramref name="step"/>, which <paramref name="key"/> names, is marked.</summary>
    Task<data.@this> Has(Step step, string key);

    /// <summary>Marks <paramref name="step"/>, which <paramref name="key"/> names: it has run.</summary>
    Task<data.@this> Add(Step step, string key);
}
