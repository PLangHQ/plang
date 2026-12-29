using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.option;

/// <summary>An option is made in place of the typed Data an action would be handed, never beside it.</summary>
public class OptionBytesTests : NeverSetFixture
{
    [Test]
    public async Task AnOption_AllocatesWhatTheTypedDataDoes()
    {
        var given = new global::app.data.@this("name", "work", context: Ctx);
        var action = await Ctx.Action("timer.start()");
        // the bytes one of what make makes allocates, the JIT and statics paid first
        long Bytes(System.Func<object> make)
        {
            make();
            var from = System.GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 100; i++) make();
            return (System.GC.GetAllocatedBytesForCurrentThread() - from) / 100;
        }

        var option = Bytes(() => given.Option<global::app.type.item.text.@this>(action, "name"));
        var typed = Bytes(() => given.As<global::app.type.item.text.@this>());

        // one made over a typed Data of its own would be twice this
        await Assert.That(option).IsLessThan(typed * 3 / 2).Because($"an option {option} bytes, a typed Data {typed}");
    }
}
