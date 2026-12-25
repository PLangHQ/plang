using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using PLangEngine = global::app.@this;
using image = global::app.type.item.image.@this;

namespace PLang.Tests.App.TypeKindStrict.TypeValueModelTests;

// type.@this.Is — "does this type stand in for X" (same type, or composes it as
// a facet). image has-a path, so image Is path; variable.set keeps an image
// bound to a path slot as-is rather than downgrading it.
public class TypeIsTests
{
    private static readonly byte[] PngHeader = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    [Test] public async Task Is_SameName_True()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        await Assert.That(app.type.list["image"].Is(app.type.list["image"])).IsTrue();
    }

    [Test] public async Task Is_ImageBornFromPath_IsPath()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        var ctx = app.actor.list.User.Context;
        // Composition is the VALUE's type history: an image born from a path carries a "path"
        // entry, so the value answers `is path`. (A bare type entity does NOT — no history.)
        var path = app.actor.list.User.Context.File("/test/photo.png");
        var img = ctx.Image(path, new byte[] { 1, 2, 3 });
        await Assert.That(img.Is(app.type.list["path"])).IsTrue();
        await Assert.That(app.type.list["image"].Is(app.type.list["path"])).IsFalse();   // bare type: no history
    }

    [Test] public async Task Is_NonFacet_ImageIsNotText()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        // image has a Mime string but does NOT declare text as a facet.
        await Assert.That(app.type.list["image"].Is(app.type.list["text"])).IsFalse();
    }

    [Test] public async Task Is_NotSymmetric_PathIsNotImage()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        await Assert.That(app.type.list["path"].Is(app.type.list["image"])).IsFalse();
    }

    // set %p% = <image> as path
    private static Task<global::app.data.@this> SetAsPath(global::app.actor.context.@this ctx, image img)
        => global::PLang.Tests.Shared.Make.Action(ctx, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(ctx, "Name", "%p%", "variable"),
            ("value", img),
            ("type", new global::app.type.@this("path"))).Start(ctx);

    // bytes alone name no place: nothing makes a path of them
    [Test] public async Task Set_AnImageOfBytesAlone_AsPath_Stops()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        var ctx = app.actor.list.User.Context;

        var result = await SetAsPath(ctx, ctx.Image(PngHeader, "image/png"));

        await result.IsFailure();
        await Assert.That(result.Error!.Message).IsEqualTo("cannot make a 'path' from a image value");
        await Assert.That((await ctx.Variable.Get("p")).IsInitialized).IsFalse();
    }

    // an image made from a file is that path too: it stays the image it is, never downgraded
    [Test] public async Task Set_AnImageOfAFile_AsPath_StaysAnImage()
    {
        await using var app = global::PLang.Tests.Parent.App("/test").Testing();
        var ctx = app.actor.list.User.Context;

        await (await SetAsPath(ctx, ctx.Image(ctx.File("/test/photo.png"), PngHeader))).IsSuccess();

        var stored = await ctx.Variable.Get("p");
        await Assert.That(stored!.Type!.Name).IsEqualTo("image");
        await Assert.That((await stored.Value()) is image).IsTrue();
    }
}
