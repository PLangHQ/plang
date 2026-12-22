using Glob = global::app.type.item.path.Glob;

namespace PLang.Tests.App.Types.PathTests;

/// <summary>What a path glob covers: <c>*</c> and <c>?</c> stay in one part of the path, <c>**</c> crosses parts.</summary>
public class GlobTests
{
    [Test]
    [Arguments("/data/*", "/data/a", true)]
    [Arguments("/data/*", "/data/a/b", false)]
    [Arguments("/data/*", "/data/a/", false)]
    [Arguments("/data/*/x", "/data/a/x", true)]
    [Arguments("/data/*/x", "/data/a/b/x", false)]
    [Arguments("/data/**", "/data/a", true)]
    [Arguments("/data/**", "/data/a/b", true)]
    [Arguments("/data/?", "/data/a", true)]
    [Arguments("/data/?", "/data/ab", false)]
    [Arguments("/data/?", "/data//", false)]
    [Arguments("/data?a", "/data/a", false)]
    [Arguments("/data/*", "/other/a", false)]
    public async Task AGlob_Covers(string glob, string path, bool covered)
        => await Assert.That(new Glob(glob, StringComparison.Ordinal).Matches(path)).IsEqualTo(covered);
}
