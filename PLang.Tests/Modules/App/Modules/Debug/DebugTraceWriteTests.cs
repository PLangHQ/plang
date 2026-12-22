using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace PLang.Tests.App.Modules.Debug;

/// <summary>
/// <c>debug/this.cs</c> LLM trace writes: every block goes to the debug channel, whose backing (stderr, a
/// file) decides where it lands. Drives the provider's two asks, <c>Request</c> and <c>Response</c>, with no LLM call.
/// </summary>
public class DebugTraceWriteTests
{
    [Test] public async Task LlmBlocks_GoToTheDebugChannel_AsTheLlmSettingAsks()
    {
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        var captured = new System.IO.MemoryStream();
        app.actor.list.System.Channel.Register(new global::app.channel.type.stream.@this(app.actor.list.System.Channel,
            global::app.channel.list.@this.Debug, captured,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });
        app.debug = new global::app.module.debug.@this(app.type.list[typeof(global::app.module.debug.@this)]);
        var context = app.actor.list.System.Context;
        await app.actor.list.System.Setting.Flag("debug.setting", new Dictionary<string, object?>
        {
            ["llm"] = new Dictionary<string, object?> { ["user"] = true, ["response"] = true },
        }, context);

        await app.debug.Request([new LlmMessage { Role = "system", Content = "hidden" }, new LlmMessage { Role = "user", Content = "line one" }], null, context);
        await app.debug.Response("line two", context);

        var written = System.Text.Encoding.UTF8.GetString(captured.ToArray());
        await Assert.That(written).Contains("=== LLM USER ===");
        await Assert.That(written).Contains("line one");
        await Assert.That(written).Contains("=== LLM RESPONSE ===");
        await Assert.That(written).Contains("line two");
        await Assert.That(written).DoesNotContain("hidden");
    }
}
