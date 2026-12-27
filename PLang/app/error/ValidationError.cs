using app.actor.context;

namespace app.error;

/// <summary>
/// Error for input validation failures.
/// Example: invalid parameter value, type mismatch, out-of-range value.
/// </summary>
public class ValidationError : Error
{
    /// <summary>What is wrong with the value, each with its field and its rule (<c>%!error.validation.list%</c>); null for
    /// an error about one thing, which its message says.</summary>
    [global::app.LlmBuilder]
    public validation.list.@this? validation { get; }

    public ValidationError(string message, string key = "ValidationError", global::app.type.item.status.@this? status = null)
        : base(message, key, status) { }

    /// <summary>The value to be made <paramref name="type"/> doesn't fit it, for all in <paramref name="validation"/>.</summary>
    internal ValidationError(global::app.type.@this type, validation.list.@this validation)
        : base($"it isn't a {type}: {validation}", "ValidationError", 400)
    {
        this.validation = validation;
        _type = type;
    }

    // What the value was to be, for an error about what is in one.
    private readonly global::app.type.@this? _type;

    /// <summary>This, for a value that stands at <paramref name="place"/> in another (<c>items[0]</c>): each problem said
    /// from that one. One about no such value is as it is.</summary>
    internal ValidationError At(string place)
        => _type == null || validation == null ? this : new(_type, validation.At(place));

    public ValidationError(string message, Step step, string key = "ValidationError", global::app.type.item.status.@this? status = null)
        : base(message, step, key, status) { }

    public ValidationError(string message, actor.context.@this context, string key = "ValidationError", global::app.type.item.status.@this? status = null)
        : base(message, context, key, status) { }
}
