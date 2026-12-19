using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using System.Threading;

namespace PLang.Tests.App.Types.PathTests.Contract;

/// <summary>
/// Cross-scheme transfer. Proves the base-class default
/// CopyTo/MoveTo (ReadBytes → WriteBytes; CopyTo + Delete) work across schemes.
/// </summary>
public class CrossSchemeTests
{
    private static async Task Authorize(global::app.actor.context.@this context, params global::app.type.item.path.@this[] paths)
    {
        foreach (var path in paths) await context.App.Give(path);
    }

    [Test] public async Task CopyTo_FilePath_To_HttpPath_UsesBaseDefault_RoundTrips()
    {
        using var fileFx = new FilePathFixture();
        using var httpFx = new HttpPathFixture();
        var src = await fileFx.CreateFresh();
        var dst = await httpFx.CreateFresh();
        var context = fileFx.Context;
        await Authorize(context, src, dst);

        await src.WriteText("cross hello", context);
        var copied = await src.CopyTo(dst, overwrite: true, subfolder: true, context);
        await copied.IsSuccess();
        var read = await dst.Touch(context);
        await Assert.That((await read.Value())?.ToString()).IsEqualTo("cross hello");
    }

    [Test] public async Task CopyTo_HttpPath_To_FilePath_UsesBaseDefault_RoundTrips()
    {
        using var fileFx = new FilePathFixture();
        using var httpFx = new HttpPathFixture();
        var src = await httpFx.CreateFresh();
        var dst = await fileFx.CreateFresh();
        var context = fileFx.Context;
        await Authorize(context, src, dst);

        await src.WriteText("reverse hello", context);
        var copied = await src.CopyTo(dst, overwrite: true, subfolder: true, context);
        await copied.IsSuccess();
        var read = await dst.Touch(context);
        await Assert.That((await read.Value())?.ToString()).IsEqualTo("reverse hello");
    }

    [Test] public async Task MoveTo_FilePath_To_HttpPath_CopiesThenDeletesSource()
    {
        using var fileFx = new FilePathFixture();
        using var httpFx = new HttpPathFixture();
        var src = await fileFx.CreateFresh();
        var dst = await httpFx.CreateFresh();
        var context = fileFx.Context;
        await Authorize(context, src, dst);

        await src.WriteText("move cross", context);
        var moved = await src.MoveTo(dst, overwrite: true, context);
        await moved.IsSuccess();
        var read = await dst.Touch(context);
        await Assert.That((await read.Value())?.ToString()).IsEqualTo("move cross");
        var srcGone = await src.Exists(context);
        await Assert.That((await srcGone.Value())).IsEqualTo(false);
    }
}
