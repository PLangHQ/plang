using TUnit.Core.Interfaces;

namespace PLang.Tests.Js;

/// <summary>Each browser test has a Chromium of its own, a few hundred megabytes: at most this many at once.</summary>
public record Browsers : IParallelLimit
{
    public int Limit => 2;
}
