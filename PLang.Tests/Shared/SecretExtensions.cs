using sensitive = global::app.type.item.sensitive.@this;

namespace PLang.Tests;

public static class SecretExtensions
{
    /// <summary>A secret of <paramref name="characters"/>, born holding the app's type: a key, as a setting or an identity
    /// holds one.</summary>
    public static sensitive Secret(this global::app.actor.context.@this context, string characters)
        => new(characters, context.App.type.list[typeof(sensitive)]);
}
