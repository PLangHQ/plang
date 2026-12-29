namespace PLang.Tests.App.Modules.variable;

/// <summary>
/// <c>\%</c> is a plain <c>%</c>. The rule counts only right before a <c>%</c>: <c>\%</c> is a percent that opens no
/// variable, <c>\\</c> before it a plain <c>\</c>. The text is kept as the step wrote it; the <c>\</c> goes where its
/// variables are filled in.
/// </summary>
public class PlainPercentTests : NeverSetFixture
{
    // ---- what opens a variable ----

    [Test]
    // none opens: an odd number of \ before the %
    [Arguments(@"\%a%", "")]
    [Arguments(@"\\\%a%", "")]
    [Arguments(@"\%apple\%", "")]
    [Arguments(@"\% off", "")]
    [Arguments(@"50\%", "")]
    // nor does \% close one
    [Arguments(@"20%off\%", "")]
    // an even number: the % is as usual
    [Arguments(@"\\%a%", "%a%")]
    [Arguments(@"\%a% %b%", "%b%")]
    public async Task APercentAfterAnOddNumberOfBackslashes_OpensNoVariable(string text, string variables)
    {
        var parser = new global::app.type.item.variable.parser.@this(text, App.type.list);

        await Assert.That(string.Join(",", parser.Variable.Select(v => v.Text))).IsEqualTo(variables);
        await Assert.That(string.Join(",", parser.Error.Select(e => e.Message))).IsEqualTo("");
    }

    // ---- what is filled in ----

    [Test]
    public async Task ATextHoldingBoth_FillsInOnlyTheVariable()
    {
        await Ctx.Variable.Set("name", "Anna");
        var goal = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(App, Make.Goal(Ctx, "Start",
            Make.Step("set %x%", Make.Action(Ctx, "variable", "set", ("Name", "x"), ("Value", @"\%name% %name%")))));

        var result = await goal.Start(Ctx);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("x")).IsEqualTo("%name% Anna");
    }

    [Test]
    public async Task APercentThatWouldCloseAVariable_IsAPlainPercent()
    {
        var result = await Run(@"variable.set(Name=%x%, Value=""20%off\%"")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("x")).IsEqualTo("20%off%");
    }

    // a value another plang sent is not a template here, though it arrives marked as one: nothing from outside loses a \
    [Test]
    public async Task AMarkedValueFromAnotherPlang_IsKeptAsItCame()
    {
        App.TestSigning();
        // what the other plang sends, signed: a text marked a template, written as it holds it
        var marked = App.type.list[new global::app.type.@this("text",
            template: new global::app.type.item.template.kind.plang.@this()), Ctx];
        var sent = await (await App.Identity()).Sign(
            new global::app.data.@this("x", new global::app.type.item.text.@this(@"100\% sure", marked), context: Ctx),
            global::app.View.Store, null, null, Ctx);
        using var wire = new System.IO.MemoryStream();
        await (await App.type.list.Mime("application/plang").Encode(wire, sent, Ctx, global::app.View.Store)).IsSuccess();
        await Assert.That(System.Text.Encoding.UTF8.GetString(wire.ToArray())).Contains("\"template\":\"plang\"");

        var arrived = await App.type.list.Mime("application/plang").Decode(wire.ToArray(), Ctx, global::app.View.Out);
        await arrived.IsSuccess();
        var value = await arrived.Value();

        await arrived.IsSuccess();
        await Assert.That(value!.ToString()).IsEqualTo(@"100\% sure");
    }

    // ---- formal ----

    [Test]
    // the \ before a % stand in formal as the step has them, neither doubled nor halved
    [Arguments(@"50\% off", @"""50\% off""")]
    [Arguments(@"C:\\%name%", @"""C:\\%name%""")]
    [Arguments(@"\\\%name%", @"""\\\%name%""")]
    // a \ anywhere else, a new line and a quote are escaped as JSON escapes them
    [Arguments("C:\\temp \"q\"\nnext \\% end", "\"C:\\\\temp \\\"q\\\"\\nnext \\% end\"")]
    public async Task Formal_KeepsTheBackslashesBeforeAPercent(string text, string formal)
    {
        var writer = new global::app.goal.step.action.formal.Writer(Ctx);
        await new global::app.type.item.text.@this(text, App.type.list["text"]).Output(writer);

        await Assert.That(writer.ToString()).IsEqualTo(formal);
        await Assert.That(await Read($"output.write(Data={formal})")).IsEqualTo(text);
    }

    // the text a formal action's Data reads as
    private async Task<string> Read(string formal)
    {
        var step = new global::app.goal.step.@this(App.type.list) { Text = formal };
        var read = await new global::app.goal.step.action.formal.Reader(step, App.module).Read(formal, Ctx);
        await read.IsSuccess();
        var action = (global::app.goal.step.action.@this)((global::app.goal.step.action.list.@this)read.Peek()).Items(Ctx).First().Peek();
        return action["Data"]!.Value!.ToString()!;
    }

    // ---- the build's check of an answer against the step ----

    [Test]
    [Arguments(@"set %like% = ""\%apple\%""", @"variable.set(Name=%like%, Value=""\%apple\%"")")]
    [Arguments(@"set %folder% = ""C:\\%name%""", @"variable.set(Name=%folder%, Value=""C:\\%name%"")")]
    // the second %name% is the variable: the text between is judged by cutting there, not at the first
    [Arguments(@"set %x% = ""\%name% %name%""", @"variable.set(Name=%x%, Value=""\%name% %name%"")")]
    public async Task ARightAnswer_IsNotComplainedAbout(string text, string answer)
    {
        var step = new global::app.goal.step.@this(App.type.list) { Text = text };
        var read = await new global::app.goal.step.action.formal.Reader(step, App.module).Read(answer, Ctx);
        await read.IsSuccess();
        foreach (var row in ((global::app.goal.step.action.list.@this)read.Peek()).Items(Ctx))
            step.Code.Add((global::app.goal.step.action.@this)row.Peek());

        await Assert.That(string.Join("\n", await step.Cover(Ctx))).IsEqualTo("");
    }

    // ---- every place a step writes a text ----

    [Test]
    public async Task APathOption_HasAPlainPercent()
    {
        var result = await Run(@"file.save(Path=""a\%b.txt"", Value=""x"")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(string.Join(",", System.IO.Directory.GetFiles(Dir, "*.txt").Select(System.IO.Path.GetFileName)))
            .IsEqualTo("a%b.txt");
    }

    [Test]
    [Arguments(@"variable.set(Name=%x%, Value=[""a\%b""])", "output.write(Data=%x[0]%)")]
    [Arguments(@"variable.set(Name=%x%, Value={k: ""a\%b""})", "output.write(Data=%x.k%)")]
    public async Task AListsRowAndADictsValue_HaveAPlainPercent(string set, string write)
    {
        Listen();

        var result = await Run(set, write);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains("a%b");
        await Assert.That(Output).DoesNotContain("\\");
    }

    // ---- a text from outside ----

    private void Holds(string file, string content)
        => System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, file), content);

    [Test]
    [Arguments(@"\%a\% and \\%a%")]
    [Arguments(@"\%a% %a%")]
    public async Task AFileReadPlainly_KeepsItsBackslashes(string content)
    {
        Holds("t.txt", content);
        Listen();

        var result = await Run("variable.set(Name=%a%, Value=\"filled\")",
            "file.read(Path=\"t.txt\"); variable.set(Name=%x%, Value=%!data%)", "output.write(Data=%x%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains(content);
    }

    [Test]
    [Arguments(@"\%a\%", "%a%")]
    [Arguments(@"\%a% %a%", "%a% filled")]
    public async Task AFileReadWithItsVariablesFilledIn_HasAPlainPercent(string content, string filled)
    {
        Holds("t.txt", content);
        Listen();

        var result = await Run("variable.set(Name=%a%, Value=\"filled\")",
            "file.read(Path=\"t.txt\", Template=\"plang\"); variable.set(Name=%x%, Value=%!data%)", "output.write(Data=%x%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains(filled);
        await Assert.That(Output).DoesNotContain("\\");
    }

    // in the file's bytes the \ is doubled, as json writes it; the text it holds is \%name%
    // two \ in the file's bytes, then four
    [Arguments(@"{""k"": ""\\%name%""}", "%name%")]
    [Arguments(@"{""k"": ""\\\\%name%""}", @"\Anna")]
    [Test]
    public async Task AJsonFileReadWithItsVariablesFilledIn_CountsItsBackslashesAsJsonDoes(string content, string filled)
    {
        Holds("t.json", content);
        Listen();

        var result = await Run("variable.set(Name=%name%, Value=\"Anna\")",
            "file.read(Path=\"t.json\", Template=\"plang\"); variable.set(Name=%x%, Value=%!data%)",
            "variable.set(Name=%k%, Value=%x.k%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("k")).IsEqualTo(filled);
    }
}
