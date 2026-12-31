namespace app.module.db;

/// <summary>An action whose SQL is run for each row it is given: every one in a list, or the one a form is.</summary>
public interface IRow : ISql
{
    /// <summary>The list, or the form.</summary>
    data.@this? Row { get; }

    /// <summary>For each <c>@name</c> in the SQL that a row says, the row's field it takes its value from.</summary>
    data.@this<dict>? Field { get; }
}
