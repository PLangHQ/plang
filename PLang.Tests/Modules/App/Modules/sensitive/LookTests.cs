namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>What is asked of bytes nobody has read before they are pasted: the value is looked through for a secret, and nothing of it
/// is kept.
/// </summary>
public class LookTests : SensitiveFixture
{
    private const int Characters = 4_000_000;

    // a copy of the text, in any form, is at least a byte per character
    [Test]
    public async Task ALook_KeepsNoCopyOfTheValue()
    {
        var data = Ctx.Ok(new global::app.type.item.dict.@this(App.type.list[typeof(global::app.type.item.dict.@this)])
            .Set("page", new string('x', Characters)));
        await global::app.View.Use.Look(data.Peek(), Ctx);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var look = global::app.View.Use.Look(data.Peek(), Ctx);
        var taken = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(look.IsCompletedSuccessfully).IsTrue().Because("it never leaves this thread, so its bytes are all counted");
        await look;
        await Assert.That(taken).IsLessThan(Characters / 2);
    }

    private global::app.data.@this Nested(int levels, object inner)
    {
        var type = App.type.list[typeof(global::app.type.item.dict.@this)];
        var value = new global::app.type.item.dict.@this(type).Set("a", inner);
        for (var level = 1; level < levels; level++)
            value = new global::app.type.item.dict.@this(type).Set("a", value);
        return Ctx.Ok(value);
    }

    [Test]
    public async Task ASecretFarIn_IsFound()
    {
        var thrown = await Assert.That(async () => await global::app.View.Use.Look(Nested(500, Sensitive(Password)).Peek(), Ctx))
            .Throws<global::app.error.AppException>();

        await Assert.That(thrown!.Error.Key).IsEqualTo("SecretInside");
    }

    // refused, never the end of the process
    [Test]
    public async Task AValueWithNoEndInSight_IsRefused()
    {
        var thrown = await Assert.That(async () => await global::app.View.Use.Look(Nested(1500, "x").Peek(), Ctx))
            .Throws<global::app.error.AppException>();

        await Assert.That(thrown!.Error.Key).IsEqualTo("ValueTooDeep");
    }
}
