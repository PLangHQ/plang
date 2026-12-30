namespace app.module.db.touch;

/// <summary>
/// What a statement would do to the tables of a database, as the database answers it without running the statement. A
/// database that can't say something leaves it null, so that nothing is made up in its place.
/// </summary>
public sealed class @this
{
    /// <summary>Why the statement can't be run; null when it can.</summary>
    public Error? Error { get; init; }

    /// <summary>Whether the database can say what the statement does. One that can't is given no statement to run by a
    /// build.</summary>
    public bool IsKnown { get; init; } = true;

    /// <summary>The tables it touches; null when the database can't say which columns those are.</summary>
    public IReadOnlyList<table.@this>? Table { get; init; } = [];

    /// <summary>The texts written in the statement itself, where a value of the step's would be given beside it.</summary>
    public IReadOnlyList<string> Text { get; init; } = [];

    /// <summary>The tables as a <c>.pr</c> has them, json written as it is: <c>{"users": {"read": ["name"]}}</c>. One that more
    /// than one database has is written once, with what is touched in any of them.</summary>
    internal global::app.type.item.@this Written(actor.context.@this context)
    {
        var type = context.App.type.list["item"];
        return type.kind["json"]!.Make(System.Text.Json.JsonSerializer.Serialize(
            (Table ?? []).GroupBy(table => table.Table.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(table => table.Key,
                table => table.SelectMany(each => each.Written).GroupBy(word => word.Name).ToDictionary(word => word.Key,
                    word => word.Any(each => each.Column is ["*"]) ? ["*"] : word.SelectMany(each => each.Column).Distinct(StringComparer.OrdinalIgnoreCase).ToList())),
            new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }), type.Kinded("json"), null);
    }
}
