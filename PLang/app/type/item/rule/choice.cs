namespace app.type.item.rule;

/// <summary>A rule that asks whether a value fits other types, and may have it be one of them too.</summary>
internal abstract class choice : global::app.type.rule.@this
{
    /// <summary>What the value is by itself is asked first: a part that asks about a field that is wrong has no
    /// answer.</summary>
    internal override int Turn => 1;

    /// <summary>A field that wasn't sent is its default before it is asked about.</summary>
    internal sealed override ValueTask<item.@this?> Part(item.@this sent, global::app.type.@this type, global::app.type.schema.make.@this make)
        => Part(make.Filled(type, sent), make);

    private protected abstract ValueTask<item.@this?> Part(item.@this item, global::app.type.schema.make.@this make);
}

/// <summary>A value fits one of <paramref name="types"/>, and is the first it fits.</summary>
internal class anyOf(IReadOnlyList<global::app.type.@this> types) : choice
{
    internal override string Word => "anyOf";

    internal override IReadOnlyList<global::app.type.@this> Parts => types;

    private protected override async ValueTask<item.@this?> Part(item.@this item, global::app.type.schema.make.@this make)
    {
        var wrong = new List<List<global::app.error.validation.@this>>();
        var isAnswered = true;
        foreach (var type in types)
        {
            var answer = await make.Fit(type, item);
            var untold = make.Untold(answer);
            if (untold.Count == 0) return answer.Made;
            isAnswered &= untold.Count == answer.Problem.Count;
            wrong.Add(untold);
        }
        if (!isAnswered) return null;
        // what is wrong whichever it is, is told as that
        var shared = wrong[0].FindAll(one => wrong.TrueForAll(each => each.Exists(other => other.Field == one.Field && other.Message == one.Message)));
        make.Tell(shared);
        if (!wrong.Exists(each => each.Count == shared.Count))
            make.Tell(this, "must fit one of these: " + string.Join(", or ", types.Select((type, at) => type.Schema?.Name ?? make.Lack(wrong[at]))));
        return null;
    }
}

/// <summary>As <c>anyOf</c>: a value that fits two is the first.</summary>
internal sealed class oneOf(IReadOnlyList<global::app.type.@this> types) : anyOf(types)
{
    internal override string Word => "oneOf";
}

/// <summary>A value doesn't fit <paramref name="type"/>. It only refuses: what the value is, the other words say.</summary>
internal sealed class not(global::app.type.@this type) : choice
{
    internal override string Word => "not";

    private protected override async ValueTask<item.@this?> Part(item.@this item, global::app.type.schema.make.@this make)
    {
        if ((await make.Fit(type, item)).Problem.Count == 0) make.Tell(this, "is what it may not be");
        return null;
    }
}

/// <summary>A value that fits <paramref name="type"/> is <paramref name="then"/> too, any other
/// <paramref name="else"/>; null where the file says nothing of it.</summary>
internal sealed class @if(global::app.type.@this type, global::app.type.@this? then, global::app.type.@this? @else) : choice
{
    internal override string Word => "if";

    internal override IReadOnlyList<global::app.type.@this> Parts => [.. new[] { then, @else }.OfType<global::app.type.@this>()];

    private protected override async ValueTask<item.@this?> Part(item.@this item, global::app.type.schema.make.@this make)
    {
        var answer = await make.Fit(type, item);
        // it asks about something that is told to be wrong already
        if (make.Untold(answer).Count < answer.Problem.Count) return null;
        if ((answer.Problem.Count == 0 ? then : @else) is not { } part) return null;
        var made = await make.Fit(part, item);
        make.Tell(make.Untold(made));
        return made.Made;
    }
}
