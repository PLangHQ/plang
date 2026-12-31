namespace app.module.webserver.type.port;

/// <summary>A port as a step or a setting says it: a whole number a machine has a port for.</summary>
internal readonly record struct @this(global::app.type.item.number.@this Number)
{
    /// <summary>Why it is no port; null when it is one.</summary>
    internal global::app.error.@this? Refused
        => Number.ToDouble() is >= 0 and <= 65535 and var number && number == System.Math.Truncate(number) ? null
            : new($"{Number} is no port: one is a whole number from 0 (any that is free) to 65535", "PortRefused", 400);
}
