using PLang.Tests.App.Modules.variable;
using View = app.module.screen.type.screen.view.@this;

namespace PLang.Tests.App.actions.screen;

/// <summary>A frame drawn in a view is read when it's drawn: a file read from disk holds a frame as bytes do.</summary>
public class ViewDrawTests : NeverSetFixture
{
    private async Task<global::app.data.@this> Drawn(string file)
    {
        var opened = View.Start("Test", 16, 8, null, null, Ctx);
        await opened.IsSuccess();
        await Ctx.Variable.Set("screen", (await opened.Value())!);
        try { return await Run($"file.read(Path=\"{file}\"); variable.set(Name=%frame%, Value=%!data%)", "screen.draw(Data=%frame%, Screen=%screen%)"); }
        finally { (await opened.Value())!.Close(); }
    }

    [Test]
    public async Task AFrameReadFromAFile_IsDrawn()
    {
        // a frame's message with no rectangle in it
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Dir, "frame.bin"), [1, 0, 0]);

        var result = await Drawn("frame.bin");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    [Test]
    public async Task AFrameThatCannotBeRead_AnswersItsOwnError()
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "frame.json"), "{\"a\": ");

        var result = await Drawn("frame.json");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsNotEqualTo("BadFrame").Because(Why(result));
    }

    [Test]
    public async Task WhatIsNoFrame_IsBadFrame()
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "note.txt"), "hello");

        var result = await Drawn("note.txt");

        await Assert.That(result.Error?.Key).IsEqualTo("BadFrame").Because(Why(result));
    }
}
