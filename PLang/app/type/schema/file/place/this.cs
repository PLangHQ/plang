namespace app.type.schema.file.place;

/// <summary>Where in a schema's <paramref name="File"/> something is said: the <paramref name="Field"/> it is about, as a
/// program writes its path; empty for the whole.</summary>
internal readonly record struct @this(file.@this File, string Field)
{
    /// <summary>The place of the field <paramref name="name"/> in this.</summary>
    internal @this Of(string name) => this with { Field = Field.Length == 0 ? name : $"{Field}.{name}" };

    /// <summary>The place of each row of this.</summary>
    internal @this Row => this with { Field = $"{Field}[]" };

    /// <summary>What is said here can't be used, and <paramref name="why"/>.</summary>
    internal global::app.error.DeclinedException Refused(string why)
        => new(new global::app.error.@this(
            $"{File.Path.Raw} is no schema plang can use{(Field.Length == 0 ? "" : $", at `{Field}`")}: {why}", "SchemaInvalid", 400));
}
