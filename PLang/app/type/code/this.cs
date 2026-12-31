namespace app.type.code;

/// <summary>
/// PLang <c>code</c> value — a source-text snippet plus its language. The
/// LLM picks <c>code</c> over <c>string</c> for snippets so downstream
/// actions (run/validate/format, all follow-ups) can dispatch on
/// <see cref="Language"/>.
///
/// <para>Kind is the language (<c>"csharp"</c>, <c>"python"</c>, …) or
/// <c>"text"</c> when language can't be detected — derived at build by
/// <see cref="Build"/>.</para>
/// </summary>
[global::app.Attributes.PlangType("code")]
[global::app.Attributes.Format("")]
[global::app.Attributes.Format("cs", "text/x-csharp")]
[global::app.Attributes.Format("js", "text/javascript", ".js", ".mjs")]
[global::app.Attributes.Format("ts", "text/typescript")]
[global::app.Attributes.Format("py", "text/x-python")]
[global::app.Attributes.Format("java", "text/x-java")]
[global::app.Attributes.Format("cpp", "text/x-c++src")]
[global::app.Attributes.Format("h", "text/x-chdr")]
[global::app.Attributes.Format("html", "text/html", ".html", ".htm")]
[global::app.Attributes.Format("css", "text/css")]
[global::app.Attributes.Format("go", "text/x-go")]
[global::app.Attributes.Format("rb", "text/x-ruby")]
[global::app.Attributes.Format("sh", "text/x-shellscript")]
[global::app.Attributes.Format("bat", "text/x-bat")]
[global::app.Attributes.Format("ps1", "text/x-powershell")]
public sealed partial class @this : global::app.type.item.@this, global::app.type.item.IEncode<@this>
{
    /// <summary>Code's formats are text: written as text writes.</summary>
    public static System.Threading.Tasks.Task<global::app.data.@this> Encode(System.IO.Stream stream,
        global::app.data.@this data, global::app.actor.context.@this context, global::app.View view,
        System.Text.Encoding? encoding, System.Threading.CancellationToken ct)
        => global::app.type.item.text.@this.Encode(stream, data, context, view, encoding, ct);

    public static string Shape => "string";

    [global::app.Out, global::app.Store]
    public string Source { get; }

    [global::app.Out, global::app.Store]
    public string Language { get; }

    /// <summary>A snippet of <paramref name="language"/>, born holding <paramref name="type"/> — the app's code.</summary>
    public @this(string source, string language, global::app.type.@this type) : base(type)
    {
        Source = source ?? "";
        Language = string.IsNullOrEmpty(language) ? "text" : language;
    }

    public override System.Threading.Tasks.Task<bool> AsBooleanAsync(global::app.actor.context.@this context)
        => System.Threading.Tasks.Task.FromResult(!string.IsNullOrEmpty(Source));

    /// <summary>Code with no characters is empty.</summary>
    public override System.Threading.Tasks.ValueTask<bool> IsEmpty(global::app.actor.context.@this context) => new(Source.Length == 0);

    /// <summary>Whether <paramref name="needle"/> is somewhere in the source, as a text has it: whatever the case, and one
    /// that holds nothing is in no code.</summary>
    public override async System.Threading.Tasks.ValueTask<bool> Contains(global::app.data.@this needle)
        => await needle.Value() is { IsNull: false } value
           && Source.Contains(await value.Letters(needle.Context), System.StringComparison.OrdinalIgnoreCase);

    // just above text: a text it is compared with is asked as code's characters
    public override int Rank => 105;

    /// <summary>Equality only: code equals another, or a text, with the same characters.</summary>
    protected override System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(
        global::app.type.item.@this other, global::app.actor.context.@this context)
        => other is not global::app.type.item.text.@this text ? base.Order(other, context)
            : new(Is(text.ToString()) ? global::app.data.Comparison.Equal : global::app.data.Comparison.NotEqual);

    // the one place its characters are compared: whatever the case, as a text's are
    private bool Is(string source) => string.Equals(Source, source, System.StringComparison.OrdinalIgnoreCase);

    public override bool Equals(object? obj) => obj is @this other && Is(other.Source);

    public override int GetHashCode() => System.StringComparer.OrdinalIgnoreCase.GetHashCode(Source);

    public override string ToString() => Source;

    /// <summary>Code writes its own form — its source — in every view.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        writer.String(Source);
        return default;
    }
}
