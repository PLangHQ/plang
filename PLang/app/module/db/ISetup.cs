namespace app.module.db;

/// <summary>An action that makes, changes or drops what the database is made of. Only a step of Setup does.</summary>
public interface ISetup : ISql
{
    /// <summary>Why it is refused anywhere else.</summary>
    Error Outside => new("A table, a view or an index is made, changed and dropped in Setup, by a step of its own, and nowhere else.",
        "OutsideSetup", 403);
}
