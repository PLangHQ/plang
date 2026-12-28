namespace PLang.Tests.App.Modules.file;

/// <summary>What is added to a file is written as a save writes it there, between its prefix and its postfix. The value is
/// judged for a secret alone; bytes that are no text are refused, and the file stays as it was.</summary>
public class AppendTests : sensitive_.SensitiveFixture
{
    private string File(string name) => System.IO.Path.Combine(Dir, name);

    private async Task<string> Added(string to, params string[] steps)
    {
        var ran = await Run(steps);
        await Assert.That(ran.Success).IsTrue().Because(Why(ran));
        return await System.IO.File.ReadAllTextAsync(File(to));
    }

    [Test]
    public async Task ThePrefixAndThePostfix_StandAroundTheValue()
        => await Assert.That(await Added("log.txt", "file.append(Path=\"log.txt\", Value=1.5, Prefix=\"- \", Postfix=\"\\n\")",
            "file.append(Path=\"log.txt\", Value=\"two\", Prefix=\"- \", Postfix=\"\\n\")")).IsEqualTo("- 1.5\n- two\n");

    // the file's format writes the value, as a save's: in a .jsonl a record is a line of its own
    [Test]
    public async Task InAJsonlFile_EachRecordIsALine()
        => await Assert.That(await Added("log.jsonl", "file.append(Path=\"log.jsonl\", Value={\"a\": 1})",
            "file.append(Path=\"log.jsonl\", Value={\"a\": 2})")).IsEqualTo("{\"a\":1}\n{\"a\":2}\n");

    // a .json file holds one value: whatever is there, or nothing, it is as it was
    [Test]
    [Arguments("[1, 2]")]
    [Arguments("")]
    [Arguments(null)]
    public async Task ToAJsonFile_IsAnError_ThatNamesJsonl(string? held)
    {
        if (held != null) await System.IO.File.WriteAllTextAsync(File("orders.json"), held);

        var refused = await Run("file.append(Path=\"orders.json\", Value={\"a\": 1})");

        await Assert.That(refused.Error?.Key).IsEqualTo("JsonNotAppended").Because(Why(refused));
        await Assert.That(refused.Error!.Message).Contains("orders.json").And.Contains(".jsonl");
        await Assert.That(System.IO.File.Exists(File("orders.json")) ? await System.IO.File.ReadAllTextAsync(File("orders.json")) : null).IsEqualTo(held);
    }

    [Test]
    public async Task BytesThatAreText_AreAdded_AndOthersRefused()
    {
        await System.IO.File.WriteAllTextAsync(File("log.txt"), "first ");
        await System.IO.File.WriteAllTextAsync(File("text.bin"), "þrír");
        await System.IO.File.WriteAllBytesAsync(File("photo.bin"), [0xFF, 0xD8, 0xFF, 0xE0, 0x00]);
        await Added("log.txt", "file.read(Path=\"text.bin\", Type=\"binary\")", "file.append(Path=\"log.txt\", Value=%!data%)");

        var refused = await Run("file.read(Path=\"photo.bin\", Type=\"binary\")", "file.append(Path=\"log.txt\", Value=%!data%)");

        await Assert.That(refused.Error?.Key).IsEqualTo("BytesNotAppended").Because(Why(refused));
        await Assert.That(await System.IO.File.ReadAllTextAsync(File("log.txt"))).IsEqualTo("first þrír");
    }

    // the value is made what the file holds before the file is asked for, so what runs then may write there itself: an
    // image is made of the text, and the event writes to the same file
    [Test]
    public async Task AValueThatWritesTheSameFileAsItIsMade_DoesntStopForGood()
    {
        await System.IO.File.WriteAllTextAsync(File("a.svg"), "<svg/>");
        var user = App.actor.list.User;
        await user.@event.Add(new global::app.@event.code.@this(App.type.list["image"], "create", global::app.@event.When.after,
            async (_, data, context) =>
            {
                await context.File(File("all.svg")).Append(
                    new(context) { Value = context.Ok(System.Text.Encoding.UTF8.GetBytes("<!-- -->")) }, context);
                return data;
            }, user, global::app.@event.code.@this.Always));

        var ran = await Run("file.append(Path=\"all.svg\", Value=\"a.svg\")").WaitAsync(TimeSpan.FromSeconds(20));

        await Assert.That(ran.Success).IsTrue().Because(Why(ran));
        await Assert.That(await System.IO.File.ReadAllTextAsync(File("all.svg"))).IsEqualTo("<!-- --><svg/>");
    }

    [Test]
    public async Task ASecretTheStepNames_LandsWhole_WithWhatStandsAroundIt()
    {
        await Secret("password");

        await Assert.That(await Added("log.txt", "file.append(Path=\"log.txt\", Value=%password%, Postfix=\"\\n\")")).IsEqualTo(Password + "\n");
    }

    [Test]
    [Arguments("file.append(Path=\"log.txt\", Value=%got%)")]
    [Arguments("file.append(Path=\"log.txt\", Value=\"a\", Prefix=%password%)")]
    [Arguments("file.append(Path=\"log.txt\", Value=\"a\", Postfix=%password%)")]
    public async Task ASecretAnywhereElse_StopsIt_AndNothingIsAdded(string step)
    {
        await Secret("password");

        await StopsKeeping(await Run("variable.set(Name=%got%, Value={\"held\": %password%})", step));

        await Assert.That(System.IO.File.Exists(File("log.txt"))).IsFalse();
    }
}
