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

    // a .json file that is added to is a list: what follows its last row stays where it was
    [Test]
    [Arguments(null, "2", "[2]")]
    [Arguments("", "2", "[2]")]
    [Arguments(" \n", "2", " \n[2]")]
    [Arguments("[]", "2", "[2]")]
    [Arguments(" [ ]\n", "2", " [2 ]\n")]
    [Arguments("[1]", "2", "[1,2]")]
    [Arguments("[1\n] \r\n", "2", "[1,2\n] \r\n")]
    // its rows, as a list is laid out
    [Arguments("[1]", "[2, 3]", "[1,2,\n  3]")]
    [Arguments("[1]", "[]", "[1]")]
    [Arguments("{\"a\": 1}\n", "2", "[{\"a\": 1}\n,2]")]
    [Arguments("1", "[2, 3]", "[1,2,\n  3]")]
    [Arguments("\"[\"", "[]", "[\"[\"]")]
    public async Task ToAJsonFile_ItIsTheListsNextRow(string? content, string value, string expected)
    {
        if (content != null) await System.IO.File.WriteAllTextAsync(File("orders.json"), content);

        await Assert.That(await Added("orders.json", $"file.append(Path=\"orders.json\", Value={value})")).IsEqualTo(expected);
    }

    // more space after the last row than is read at once
    [Test]
    public async Task ToAJsonFile_WithMuchSpaceAtItsEnd()
    {
        var space = new string(' ', 1000);
        await System.IO.File.WriteAllTextAsync(File("orders.json"), $"{space}[1{space}]{space}");

        await Assert.That(await Added("orders.json", "file.append(Path=\"orders.json\", Value=2)")).IsEqualTo($"{space}[1,2{space}]{space}");
    }

    [Test]
    [Arguments("[1")]
    [Arguments("[")]
    [Arguments("[1] 2")]
    [Arguments("{\"a\": 1")]
    [Arguments("1 2")]
    [Arguments("hidden words")]
    public async Task ToAFileThatIsNoJson_IsAnError_AndTheFileIsAsItWas(string content)
    {
        await System.IO.File.WriteAllTextAsync(File("orders.json"), content);

        var refused = await Run("file.append(Path=\"orders.json\", Value=2)");

        await Assert.That(refused.Error?.Key).IsEqualTo("NotAppended").Because(Why(refused));
        await Assert.That(refused.Error!.Message).Contains("orders.json");
        await Assert.That(refused.Error.list.Single().Message).Contains("no valid json").And.DoesNotContain("hidden");
        await Assert.That(await System.IO.File.ReadAllTextAsync(File("orders.json"))).IsEqualTo(content);
    }

    // all that is added is one json value: a line break is only space there, a dash is not
    [Test]
    public async Task ToAJsonFile_ALineBreakAfterIt_IsNothing_AndADashBefore_IsAnError()
    {
        await Assert.That(await Added("orders.json", "file.append(Path=\"orders.json\", Value=1, Postfix=\"\\n\")")).IsEqualTo("[1]");

        var refused = await Run("file.append(Path=\"orders.json\", Value={\"a\": 1}, Prefix=\"- \")");

        await Assert.That(refused.Error?.Key).IsEqualTo("NotAppended").Because(Why(refused));
        await Assert.That(await System.IO.File.ReadAllTextAsync(File("orders.json"))).IsEqualTo("[1]");
    }

    // the file is four bytes from the largest its disk takes (none of it is there but its ends), so the first bytes of what
    // is added land and the rest is refused
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("log.jsonl", "", "1\n")]
    [Arguments("log.txt", "", "one")]
    [Arguments("orders.json", "[", "1 ] \n")]
    public async Task AnAppendThatBreaksHalfway_LeavesTheFileAsItWas(string name, string start, string end)
    {
        long length;
        await using (var file = System.IO.File.Create(File(name)))
        {
            long most = 0;
            for (var step = 1L << 62; step > 0; step /= 2)
            {
                try { file.SetLength(most + step); most += step; }
                catch (Exception ex) when (ex is System.IO.IOException or ArgumentException) { }
            }
            length = most - 4;
            file.SetLength(length);
            file.Write(System.Text.Encoding.UTF8.GetBytes(start));
            file.Position = length - end.Length;
            file.Write(System.Text.Encoding.UTF8.GetBytes(end));
        }

        var broke = await Run($"file.append(Path=\"{name}\", Value=\"a text of more than four bytes\")");

        await Assert.That(broke.Success).IsFalse();
        await using var after = System.IO.File.OpenRead(File(name));
        await Assert.That(after.Length).IsEqualTo(length);
        after.Position = length - end.Length;
        await Assert.That(await new System.IO.StreamReader(after).ReadToEndAsync()).IsEqualTo(end);
    }

    // a stream that says how much of it was read
    private sealed class Counted(byte[] content) : System.IO.MemoryStream(content)
    {
        public long Bytes { get; private set; }

        public override int ReadByte() { Bytes++; return base.ReadByte(); }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            var length = await base.ReadAsync(buffer, ct);
            Bytes += length;
            return length;
        }
    }

    // a list of 1,000,000 bytes: its first characters and its end are read, some hundred bytes, never what is between
    [Test]
    public async Task AddingToABigList_ReadsOnlyItsEnd()
    {
        var file = new Counted(System.Text.Encoding.UTF8.GetBytes($"[\"{new string('a', 1_000_000)}\"]"));

        var (from, end) = await App.type.list["item"].kind["json"]!.Append("2"u8.ToArray(), () => Task.FromResult<System.IO.Stream>(file));

        await Assert.That(from).IsEqualTo(1_000_003);
        await Assert.That(System.Text.Encoding.UTF8.GetString(end)).IsEqualTo(",2]");
        await Assert.That(file.Bytes).IsLessThan(100_000);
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
