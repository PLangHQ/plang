using System.Numerics;
using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using data = global::app.data.@this;
using type = global::app.type.@this;

namespace PLang.Tests.App.LazyDeserialize.IntegrationCutsTests;

// Cut 2 — touch materialises correctly. A `config.json` read as
// `{object, json}`; a `report.csv` read as `{table, csv}`; a number read
// as `{number, biginteger}`; an image read as `{image, png}`. **Stamping
// the type does not parse** — untouched, `%cfg%` is still the json
// *string* even though `type=object`. Touched, `%cfg.port%` materialises
// and returns the parsed field. The csv navigates by row/column once
// touched.
public class Cut2_TouchMaterializes
{
    // 1x1 png.
    private const string Png1x1 =
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGNgYGAAAAAEAAH2FzhVAAAAAElFTkSuQmCC";

    private static global::app.@this NewApp(out string root)
    {
        root = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-cut2-" + System.Guid.NewGuid().ToString("N")[..8]);
        return global::PLang.Tests.Root.App(root);
    }

    [Test] public async Task Cut2_ConfigJson_UntouchedIsRawBytes_NavigatedReturnsField()
    {
        await using var app = NewApp(out var root);
        var p = app.actor.list.User.Context.File(System.IO.Path.Combine(root, "config.json"));
        await (await p.WriteText("{\"port\":8080}", app.actor.list.User.Context)).IsSuccess();

        var d = await p.Decoded(app.actor.list.User.Context);
        await Assert.That(d.Raw is byte[]).IsTrue(); // untouched = raw bytes (the flip; Peek is the source carrier)
        await Assert.That(d.MaterializeCount()).IsEqualTo(0);
        await Assert.That((await (await d.Get("port")).Value())?.ToString()).IsEqualTo("8080"); // navigate materializes
        await Assert.That(d.MaterializeCount()).IsEqualTo(1);
    }

    [Test] public async Task Cut2_ReportCsv_UntouchedIsRawBytes_NavigatedReturnsRowColumn()
    {
        await using var app = NewApp(out var root);
        var p = app.actor.list.User.Context.File(System.IO.Path.Combine(root, "report.csv"));
        await (await p.WriteText("name,age\nAda,36\n", app.actor.list.User.Context)).IsSuccess();

        var d = await p.Decoded(app.actor.list.User.Context);
        await Assert.That(d.Raw is byte[]).IsTrue(); // untouched = raw bytes (the flip; Peek is the source carrier)
        await Assert.That(d.MaterializeCount()).IsEqualTo(0);
        await Assert.That((await (await (await (await d.Get("rows")).Get("0")).Get("name")).Value())?.ToString()).IsEqualTo("Ada");
    }

    [Test] public async Task Cut2_BigIntegerString_ReadsLossless_OnArithmetic()
    {
        await using var app = NewApp(out _);
        var ctx = app.actor.list.User.Context;
        const string big = "9999999999999999999999";
        var d = global::PLang.Tests.Shared.Make.FromRaw(big, ctx.App.type.list[new type("number", "biginteger"), ctx], ctx, "n");
        await Assert.That(((global::app.type.item.number.@this)(await d.Value())!).BoxedValue).IsTypeOf<BigInteger>();
        await Assert.That(((global::app.type.item.number.@this)(await d.Value())!).Clr<BigInteger>()).IsEqualTo(BigInteger.Parse(big)); // lossless
    }

    // The image materialises only when its value is touched (e.g. width), not
    // at scalar/output access — scalar hands back the raw bytes.
    [Test] public async Task Cut2_ImagePng_MaterializesOnly_WhenWidthRead()
    {
        await using var app = NewApp(out _);
        var ctx = app.actor.list.User.Context;
        var bytes = System.Convert.FromBase64String(Png1x1);
        var d = global::PLang.Tests.Shared.Make.FromRaw(bytes, ctx.App.type.list[new type("image", "png"), ctx], ctx, "img");

        await Assert.That(d.Raw is byte[]).IsTrue();   // scalar = raw bytes, no decode (Peek is the source carrier)
        await Assert.That(d.MaterializeCount()).IsEqualTo(0);

        await Assert.That((await d.Value())).IsTypeOf<global::app.type.item.image.@this>(); // touch materializes
        await Assert.That(d.MaterializeCount()).IsEqualTo(1);
    }
}
