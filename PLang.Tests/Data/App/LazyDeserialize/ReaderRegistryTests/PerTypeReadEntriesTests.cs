using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace PLang.Tests.App.LazyDeserialize.ReaderRegistryTests;

// Each type's token reader is in the registry under its kind — the existence pins.
public class PerTypeReadEntriesTests
{
    // number reads through its typed reader (each storage kind reads its own token).
    [Test] public async Task Reader_Of_NumberInt_ReturnsTypedReader()
    {
        var r = global::PLang.Tests.Root.Code(global::app.Wiring.none).type.Reader;
        await Assert.That(r.Typed("number", "int", null)).IsNotNull();
    }
    [Test] public async Task Reader_Of_NumberBigInteger_ReturnsTypedReader()
    {
        var r = global::PLang.Tests.Root.Code(global::app.Wiring.none).type.Reader;
        await Assert.That(r.Typed("number", "biginteger", null)).IsNotNull();
    }
}
