using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace PLang.Tests.App.TypeKindStrict.SetAndStrictTests;

public class StrictRunTests
{
    private global::app.@this _app = null!;

    [Before(Test)]
    public void Setup() { _app = new global::app.@this("/app", global::PLang.Tests.Parent.Actor).Testing(); }

    private static readonly byte[] GifBytes = new byte[]
    {
        0x47,0x49,0x46,0x38,0x37,0x61,0x01,0x00,0x01,0x00,0x80,0x00,0x00,0x00,0x00,0x00,
        0xFF,0xFF,0xFF,0x2C,0x00,0x00,0x00,0x00,0x01,0x00,0x01,0x00,0x00,0x02,0x02,0x44,
        0x01,0x00,0x3B
    };
    private static readonly byte[] PngBytes = new byte[]
    {
        0x89,0x50,0x4E,0x47,0x0D,0x0A,0x1A,0x0A,0x00,0x00,0x00,0x0D,0x49,0x48,0x44,0x52,
        0x00,0x00,0x00,0x01,0x00,0x00,0x00,0x01,0x08,0x06,0x00,0x00,0x00,0x1F,0x15,0xC4,
        0x89,0x00,0x00,0x00,0x0D,0x49,0x44,0x41,0x54,0x78,0x9C,0x62,0x00,0x01,0x00,0x00,
        0x05,0x00,0x01,0x0D,0x0A,0x2D,0xB4,0x00,0x00,0x00,0x00,0x49,0x45,0x4E,0x44,0xAE,
        0x42,0x60,0x82
    };

    [Test] public async Task Run_StrictImageGifWithRuntimeVarResolvingToPng_ThrowsTypedError()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set("upload", PngBytes);
        var action = global::PLang.Tests.Shared.Make.Action(context, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(context, "Name", "%img%", "variable"),
            ("value", "%upload%"),
            ("type", new global::app.type.@this("image", "gif", true)));
        var result = await action.Start(context);
        await result.IsFailure();
        await Assert.That(result.Error?.Message ?? "").Contains("gif");
    }

    [Test] public async Task Run_StrictImageGifWithRuntimeVarResolvingToGif_Mints()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set("upload", GifBytes);
        var action = global::PLang.Tests.Shared.Make.Action(context, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(context, "Name", "%img%", "variable"),
            ("value", "%upload%"),
            ("type", new global::app.type.@this("image", "gif", true)));
        var result = await action.Start(context);
        await result.IsSuccess();
        var stored = await context.Variable.Get("img");
        await Assert.That(stored!.Type!.Name).IsEqualTo("image");
        await Assert.That(stored.Type.kind.Name).IsEqualTo("gif");
    }

    // a file read, unread, set as a strict png: its content is a gif, so the set refuses it
    [Test] public async Task Run_StrictImagePngWithAGifFileRead_IsRefused()
    {
        var root = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-strictread-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;
        await using var app = new global::app.@this(root, global::PLang.Tests.Parent.Actor).Testing();
        var context = app.actor.list.User.Context;
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(root, "photo.gif"), GifBytes);
        var read = await context.File(System.IO.Path.Combine(root, "photo.gif")).Read(context);
        await read.IsSuccess();
        await context.Variable.Set("upload", read);
        var action = global::PLang.Tests.Shared.Make.Action(context, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(context, "Name", "%img%", "variable"),
            ("value", "%upload%"),
            ("type", new global::app.type.@this("image", "png", true)));

        var result = await action.Start(context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("StrictKindMismatch");
    }

    // a dict set as a strict dict is the dict it was given: its type, its entries
    [Test] public async Task Run_StrictDictWithADict_HoldsTheDict()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set("cfg", new global::app.type.item.dict.@this(_app.type.list[typeof(global::app.type.item.dict.@this)])
            .Set("a", global::app.type.item.@this.Create(1L, context)));
        var action = global::PLang.Tests.Shared.Make.Action(context, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(context, "Name", "%x%", "variable"),
            ("value", "%cfg%"),
            ("type", new global::app.type.@this("dict", null, true)));

        await (await action.Start(context)).IsSuccess();

        var stored = await context.Variable.Get("x");
        await Assert.That(stored!.Type!.Name).IsEqualTo("dict");
        await Assert.That((await (await stored.Get("a")).Value())?.ToString()).IsEqualTo("1");
    }

    // a signed dict set as a strict dict is unchanged, so it keeps the signature that covers it, and that still verifies
    [Test] public async Task Run_StrictDictWithASignedDict_KeepsItsSignature()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set("cfg", new global::app.type.item.dict.@this(_app.type.list[typeof(global::app.type.item.dict.@this)])
            .Set("a", global::app.type.item.@this.Create(1L, context)));
        var signed = await (await context.Action("signing.sign(Data=%cfg%)")).Start(context);
        await signed.IsSuccess();
        await context.Variable.Set("cfg", signed);
        var action = global::PLang.Tests.Shared.Make.Action(context, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(context, "Name", "%x%", "variable"),
            ("value", "%cfg%"),
            ("type", new global::app.type.@this("dict", null, true)));

        await (await action.Start(context)).IsSuccess();

        var stored = await context.Variable.Get("x");
        await Assert.That(stored!.Signature).IsNotNull();
        await Assert.That(ReferenceEquals(stored.Signature, signed.Signature)).IsTrue();
        var verified = await (await context.Action("signing.verify(Data=%x%)")).Start(context);
        await verified.IsSuccess();
        await Assert.That(await verified.ToBooleanAsync()).IsTrue();
    }

    [Test] public async Task Run_NotStrict_StampsKindFromBuildHook_NoValidation()
    {
        // A reference fundamental (`as image`, no kind) parses its kind from the
        // path via the Build hook; non-strict means no content validation. (text
        // does not derive a kind from a literal — see SetMintCarriesKindTests.)
        var context = _app.actor.list.User.Context;
        var action = global::PLang.Tests.Shared.Make.Action(context, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(context, "Name", "%x%", "variable"),
            ("value", "photo.png"),
            ("type", new global::app.type.@this("image")));
        var result = await action.Start(context);
        await result.IsSuccess();
        var stored = await context.Variable.Get("x");
        await Assert.That(stored!.Type!.Name).IsEqualTo("image");
        await Assert.That(stored.Type.kind.Name).IsEqualTo("png");
    }
}
