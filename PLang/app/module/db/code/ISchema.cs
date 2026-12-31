namespace app.module.db.code;

/// <summary>A database as a build knows it: what the steps of Setup make, with no row of a program in it.</summary>
public interface ISchema
{
    /// <summary>Its tables and its views, asked for <paramref name="context"/>.</summary>
    Task<IReadOnlyList<schema.table.@this>> Table(actor.context.@this context);

    /// <summary>What the SQL of <paramref name="action"/> would do to it, or why it can't be run. Nothing is run, but for what
    /// a step of Setup makes, changes or drops, and that is undone.</summary>
    Task<touch.@this> Touch(ISql action);
}
