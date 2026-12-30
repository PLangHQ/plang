using System.Text.Json.Nodes;

namespace PLang.Tests.Shared;

/// <summary>
/// A written message or file is its data under one signature layer or more: a send's on top, and under it those who
/// signed the data. A test that looks at, or changes, what was signed goes down to it here.
/// </summary>
public static class WireLayers
{
    /// <summary>How many signature layers lie over the data.</summary>
    public static int Signatures(byte[] bytes)
    {
        var count = 0;
        for (var wire = JsonNode.Parse(bytes)!; wire["@schema"]?.GetValue<string>() == "signature"; wire = wire["value"]!) count++;
        return count;
    }

    /// <summary>The record under every signature layer.</summary>
    public static JsonNode Record(JsonNode wire)
    {
        while (wire["@schema"]?.GetValue<string>() == "signature") wire = wire["value"]!;
        return wire;
    }
}
