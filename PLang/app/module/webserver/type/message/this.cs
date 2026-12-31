namespace app.module.webserver.type.message;

/// <summary>
/// What a visitor sent, as the code provider has it: its first line, its headers, who sent it and its body. It is the
/// provider's own until the answer ends, and nobody's after: the connection's next request may use it again.
/// </summary>
public abstract class @this
{
    /// <summary>The method, as the first line has it.</summary>
    public abstract string Method { get; }

    /// <summary>What it asks for, as the first line has it.</summary>
    public abstract string Target { get; }

    /// <summary>Its headers, each name with its value; one sent twice is here twice.</summary>
    public abstract IEnumerable<KeyValuePair<string, string>> Header { get; }

    /// <summary>How many bytes it says its body is; null when it doesn't say.</summary>
    public abstract long? Length { get; }

    /// <summary>The address it came from; null when the provider has none.</summary>
    public abstract System.Net.IPAddress? Ip { get; }

    /// <summary>Its body, read as it comes.</summary>
    public abstract System.IO.Stream Body { get; }
}
