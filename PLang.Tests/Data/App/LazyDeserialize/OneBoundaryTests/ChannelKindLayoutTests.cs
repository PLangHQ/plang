using System.Linq;
using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace PLang.Tests.App.LazyDeserialize.OneBoundaryTests;

// The core's channel kinds — stream/session/message/goal/noop/test — live under `channel/type/`; a module's own is that
// module's `channel` (a web server's, which knows its answer), and nowhere else.
public class ChannelKindLayoutTests
{
    [Test] public async Task ChannelKinds_AllLiveUnder_channel_type()
    {
        var baseType = typeof(global::app.channel.@this);
        var kinds = baseType.Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && baseType.IsAssignableFrom(t))
            .ToList();
        await Assert.That(kinds).IsNotEmpty();
        foreach (var k in kinds)
            await Assert.That(k.Namespace!.StartsWith("app.channel.type.") || k.Namespace.Split('.') is ["app", "module", _, "channel"])
                .IsTrue().Because($"{k.FullName} is a channel kind and must live under app.channel.type.*, or be its module's own app.module.<name>.channel");
    }
}
