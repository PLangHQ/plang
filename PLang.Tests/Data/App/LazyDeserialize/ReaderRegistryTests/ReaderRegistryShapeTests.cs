using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace PLang.Tests.App.LazyDeserialize.ReaderRegistryTests;

// The reader registry's shape: where it lives, and its `"*"` wildcard kind.
public class ReaderRegistryShapeTests
{
    [Test] public async Task Reader_TypeExists_AtAppTypeReaderNamespace()
    {
        System.Type? t = typeof(global::app.@this).Assembly.GetType("app.type.reader.this");
        await Assert.That(t).IsNotNull();
    }

    // The reader publishes its wildcard kind as `AnyKind` — the string "*".
    [Test] public async Task Reader_HasWildcardConstant_Star()
    {
        await Assert.That(global::app.type.reader.@this.AnyKind).IsEqualTo("*");
    }
}
