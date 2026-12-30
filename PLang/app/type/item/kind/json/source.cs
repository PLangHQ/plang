namespace app.type.item.kind.json;

/// <summary>
/// json content, unread — a json file's characters. Its characters already are json, so a json document takes them as
/// they are (pasted, never quoted); in any other format it is a source's own characters. Made by the json kind
/// (<see cref="@this.Make"/>), which is its format. Asked whether it is empty, it is what it stands for: <c>{}</c> and
/// <c>[]</c> are empty.
/// </summary>
public class source : global::app.type.item.source
{
    /// <summary>json content holding <paramref name="raw"/> (characters, or their UTF-8 bytes), of
    /// <paramref name="type"/>, read by <paramref name="json"/>, off <paramref name="origin"/> when it came from a file —
    /// a template holding <paramref name="variable"/>, the build's own when <paramref name="built"/>.</summary>
    public source(object raw, global::app.type.@this type, @this json, global::app.type.item.path.@this? origin = null,
        System.Collections.Generic.IReadOnlyList<global::app.type.item.variable.@this>? variable = null, bool built = false)
        : base(raw, type, variable, origin, built, json) { }

    // What the characters stand for, once opened, per context that opened them — kept, so a truth asked first and a
    // navigation after parse once; never handed to another context (a typed row inside is born with the one that
    // parsed it). Kept while somebody else holds it: the parse holds this content in its history, so held here it would
    // keep both for as long as the context lives. Collected, the next ask parses again. Made by the first that opens it.
    private System.Runtime.CompilerServices.ConditionalWeakTable<global::app.actor.context.@this, System.WeakReference<global::app.type.item.@this>>? _opened;

    // the characters as they are: bytes are their UTF-8
    private string Characters => Raw as string ?? System.Text.Encoding.UTF8.GetString((byte[])Raw);

    // A file's characters are filled in as they are, before they are parsed, and json writes each \ as two: the \ right
    // before a % count as the text they stand for has them, and what the fill leaves of them is written as json writes
    // it, whether they hold a variable or only a \%. The build's own characters are a step's, where a \ is one, and those
    // off no file are what a file's were filled in to.
    private protected override global::app.type.item.text.@this? Text(global::app.actor.context.@this context)
    {
        if (IsBuilt || Origin == null || IsVariable || Type.Template == null || !Characters.Contains(@"\\%")) return base.Text(context);
        var characters = System.Text.RegularExpressions.Regex.Replace(Characters, @"(?<!\\)(?:\\\\)+(?=%)", written =>
        {
            var count = written.Length / 2;
            return new string('\\', count / 2 * 4 + count % 2);
        });
        return new(characters, context.App.type.list[typeof(global::app.type.item.text.@this)].Kinded(null, Type.Template), Variable);
    }

    internal override global::app.type.item.@this? Parse(global::app.actor.context.@this ctx)
    {
        if (_opened != null && _opened.TryGetValue(ctx, out var weak) && weak.TryGetTarget(out var opened)) return opened;
        var parsed = base.Parse(ctx);
        if (parsed != null) System.Threading.LazyInitializer.EnsureInitialized(ref _opened).AddOrUpdate(ctx, new(parsed));
        return parsed;
    }

    /// <summary>Whether it holds anything is what it stands for's answer — opening it is a use (<c>{}</c>, <c>[]</c>,
    /// <c>""</c>, <c>0</c>, <c>false</c> and <c>null</c> are empty). Characters that are no json answer why.</summary>
    public override async System.Threading.Tasks.Task<bool> AsBooleanAsync(global::app.actor.context.@this context)
        => Opened(context) is { } opened ? await opened.AsBooleanAsync(context) : IsTruthy();

    /// <summary>Unread, it drives every comparison it is in: it opens itself first and hands the comparison to what it
    /// stands for, which then ranks as it does.</summary>
    public override int Rank => int.MaxValue;

    /// <summary>Compared, it is what it stands for: opened, what it parses to is compared — two equal json objects are
    /// equal, and json and a dict of the same content too. Characters that are no json answer why.</summary>
    protected override async System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(global::app.type.item.@this other,
        global::app.actor.context.@this context)
        => Opened(context) is { } opened ? await opened.Compare(other, context) : await base.Order(other, context);

    // What the characters stand for, opened; characters that are no json are the asker's error, saying why.
    private global::app.type.item.@this? Opened(global::app.actor.context.@this context)
    {
        try { return Parse(context); }
        catch (System.Text.Json.JsonException shape)
        {
            throw new global::app.error.AppException(Unread(shape, new global::app.data.@this("", this, context: context)));
        }
    }

    /// <summary>json content rests: written out, it is its characters as they are, so there is nothing to open.</summary>
    public override System.Threading.Tasks.ValueTask<global::app.error.@this?> Open(global::app.actor.context.@this context)
        => default;

    /// <summary>json content is there: no json stands for a place, so there is nothing to parse.</summary>
    public override System.Threading.Tasks.Task<global::app.data.@this<global::app.type.item.@bool.@this>> Exists(
        global::app.actor.context.@this context)
        => System.Threading.Tasks.Task.FromResult(context.Ok<global::app.type.item.@bool.@this>(true));

    protected internal override System.Threading.Tasks.ValueTask Write(Writer writer)
    {
        writer.Raw(Characters);
        return default;
    }

    // A quoted value is its characters, read as json by whoever asks: that is how characters that are no json, or are nested
    // deep, are kept unread, and so a json string goes so too, or they would read alike. It is what the characters are that
    // says which, never where they stand: a value is signed at one depth and written at another, and must be the same.
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.item.wire.kind.plang.Writer writer)
    {
        if (IsPasted()) writer.Raw(Characters);
        else writer.String(Characters);
        return default;
    }

    // Half of what plang's readers read: the other half is for what a program puts around it.
    private const int Pasted = 32;

    // Whether the characters are json, no string, and not nested deep.
    private bool IsPasted()
    {
        var json = new System.Text.Json.Utf8JsonReader(Raw as byte[] ?? System.Text.Encoding.UTF8.GetBytes((string)Raw));
        try
        {
            while (json.Read())
                if (json.TokenType is System.Text.Json.JsonTokenType.String && json.CurrentDepth == 0
                    || json.TokenType is System.Text.Json.JsonTokenType.StartObject or System.Text.Json.JsonTokenType.StartArray && json.CurrentDepth >= Pasted)
                    return false;
            return true;
        }
        catch (System.Text.Json.JsonException) { return false; }
    }
}
