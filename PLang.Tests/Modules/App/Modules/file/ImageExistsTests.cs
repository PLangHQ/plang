using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.file;

/// <summary>An image named by its path and not read yet is there when its file is, and asking doesn't read it.</summary>
public class ImageExistsTests : NeverSetFixture
{
    private static readonly byte[] Png = [137, 80, 78, 71, 13, 10, 26, 10];

    [Test]
    [Arguments("here.png", "true")]
    [Arguments("gone.png", "false")]
    public async Task AnUnreadImage_AsksItsPath(string name, string there)
    {
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Dir, "here.png"), Png);

        var result = await Run($"variable.set(Name=%photo%, Value=\"{name}\", Type=\"image\")",
            "variable.exists(Name=%photo%); variable.set(Name=%seen%, Value=%!data%)",
            "variable.defined(Name=%photo%); variable.set(Name=%set%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("seen")).IsEqualTo(there);
        await Assert.That(await Held("set")).IsEqualTo("true");
        await Assert.That(((global::app.type.item.image.@this)(await Ctx.Variable.Get("photo")).Peek()).Bytes.Length).IsEqualTo(0);
    }

    // its bytes are held, so it is there, whatever became of its file
    [Test]
    public async Task AnImageInHand_IsThere()
    {
        await Ctx.Variable.Set("photo", Ctx.Image(global::app.type.item.path.@this.Resolve("/gone.png", Ctx), Png));

        var result = await Run("variable.exists(Name=%photo%); variable.set(Name=%seen%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("seen")).IsEqualTo("true");
    }
}
