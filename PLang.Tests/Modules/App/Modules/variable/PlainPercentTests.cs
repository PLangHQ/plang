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

    // a template from outside (marked one, with no variables of its own here) has nothing put into it, and its \% is
    // a %
    [Test]
    public async Task AMarkedTextWithNoVariablesHere_HasAPlainPercentAndNothingPutIn()
    {
        await Ctx.Variable.Set("a", "filled");
        var marked = App.type.list[new global::app.type.@this("text",
            template: new global::app.type.item.template.kind.plang.@this()), Ctx];
        var arrived = new global::app.data.@this("x",
            new global::app.type.item.text.@this(@"100\% sure %a%", marked, []), context: Ctx);

        var value = await arrived.Value();

        await arrived.IsSuccess();
        await Assert.That(value!.ToString()).IsEqualTo("100% sure %a%");
    }

    // ---- formal ----

    // a plain text that holds %name% would be taken for a variable, so it is written with its \%
    [Test]
    public async Task APlainTextWithPercents_StandsInFormalWithItsEscapes()
        => await Assert.That(await Written(new global::app.type.item.text.@this("%apple%", App.type.list["text"])))
            .IsEqualTo(@"""\%apple\%""");

    [Test]
    [Arguments("%apple%")]
    [Arguments(@"50\% off")]
    [Arguments(@"C:\\%name%")]
    [Arguments(@"C:\%name%")]
    [Arguments("C:\\temp \"q\"\nnext")]
    public async Task APlainText_ReadsBackFromFormalAsItself(string text)
    {
        var (read, template) = await Read(await Written(new global::app.type.item.text.@this(text, App.type.list["text"])));

        await Assert.That(read).IsEqualTo(text);
        await Assert.That(template).IsFalse();
    }

    [Test]
    public async Task ATemplate_ReadsBackFromFormalAsItself()
    {
        var marked = App.type.list[new global::app.type.@this("text",
            template: new global::app.type.item.template.kind.plang.@this()), Ctx];

        var (read, template) = await Read(await Written(new global::app.type.item.text.@this(@"\%%name%", marked)));

        await Assert.That(read).IsEqualTo(@"\%%name%");
        await Assert.That(template).IsTrue();
    }

    private async Task<string> Written(global::app.type.item.text.@this text)
    {
        var writer = new global::app.goal.step.action.formal.Writer(Ctx);
        await text.Output(writer);
        return writer.ToString();
    }

    // what formal reads as output.write's Data: its characters, and whether it is a template. A template is taken as it
    // is held (asked for its value it would fill itself in), a plain text through its value
    private async Task<(string Text, bool Template)> Read(string value)
    {
        var formal = $"output.write(Data={value})";
        var step = new global::app.goal.step.@this(App.type.list) { Text = formal };
        var read = await new global::app.goal.step.action.formal.Reader(step, App.module).Read(formal, Ctx);
        await read.IsSuccess();
        var action = (global::app.goal.step.action.@this)((global::app.goal.step.action.list.@this)read.Peek()).Items(Ctx).First().Peek();
        var held = action["Data"]!.Value!;
        return held.Type.Template != null
            ? (held.ToString()!, true)
            : ((await action["Data"]!.Data(Ctx).Value())!.ToString()!, false);
    }

    // ---- what the .pr keeps ----

    [Test]
    public async Task APlainPercent_IsKeptInThePrAsAPlainText()
    {
        var pr = await Ctx.Pr(await Goal("Start", @"variable.set(Name=%like%, Value=""\%apple\%"")"));

        using var json = System.Text.Json.JsonDocument.Parse(pr);
        var row = Rows(json.RootElement).Single(r => r.GetProperty("name").GetString() == "Value");
        await Assert.That(row.GetProperty("value").GetString()).IsEqualTo("%apple%");
        await Assert.That(row.GetProperty("type").TryGetProperty("template", out _)).IsFalse();
        await Assert.That(row.TryGetProperty("variable", out _)).IsFalse();
    }

    // every {name, type, value} row the .pr holds, however deep
    private static IEnumerable<System.Text.Json.JsonElement> Rows(System.Text.Json.JsonElement element)
    {
        if (element.ValueKind == System.Text.Json.JsonValueKind.Array)
            return element.EnumerateArray().SelectMany(Rows);
        if (element.ValueKind != System.Text.Json.JsonValueKind.Object) return [];
        var row = element.TryGetProperty("name", out _) && element.TryGetProperty("type", out _)
                  && element.TryGetProperty("value", out _);
        return (row ? [element] : Array.Empty<System.Text.Json.JsonElement>())
            .Concat(element.EnumerateObject().SelectMany(p => Rows(p.Value)));
    }

    // ---- the build's check of an answer against the step ----

    [Test]
    [Arguments(@"set %like% = ""\%apple\%""", @"variable.set(Name=%like%, Value=""\%apple\%"")")]
    [Arguments(@"set %folder% = ""C:\\%name%""", @"variable.set(Name=%folder%, Value=""C:\\%name%"")")]
    // the second %name% is the variable: the text between is judged by cutting there, not at the first
    [Arguments(@"set %x% = ""\%name% %name%""", @"variable.set(Name=%x%, Value=""\%name% %name%"")")]
    [Arguments(@"set %x% = ""100\% sure""", @"variable.set(Name=%x%, Value=""100\% sure"")")]
    // a step's single quotes are read by the same rule
    [Arguments(@"set %x% = '\%apple\%'", @"variable.set(Name=%x%, Value=""\%apple\%"")")]
    public async Task ARightAnswer_IsNotComplainedAbout(string text, string answer)
    {
        var step = new global::app.goal.step.@this(App.type.list) { Text = text };
        var read = await new global::app.goal.step.action.formal.Reader(step, App.module).Read(answer, Ctx);
        await read.IsSuccess();
        foreach (var row in ((global::app.goal.step.action.list.@this)read.Peek()).Items(Ctx))
            step.Code.Add((global::app.goal.step.action.@this)row.Peek());

        await Assert.That(string.Join("\n", await step.Cover(Ctx))).IsEqualTo("");
    }

    // an answer that doubles the \ says \ and %, where the step says %
    [Test]
    [Arguments(@"set %x% = ""\% off""", @"variable.set(Name=%x%, Value=""\\% off"")")]
    [Arguments(@"set %x% = '\%%name%\%'", @"variable.set(Name=%x%, Value=""\\%%name%\\%"")")]
    public async Task AnAnswerThatDoublesTheBackslash_IsRefused(string text, string answer)
    {
        var step = new global::app.goal.step.@this(App.type.list) { Text = text };
        var read = await new global::app.goal.step.action.formal.Reader(step, App.module).Read(answer, Ctx);
        await read.IsSuccess();
        foreach (var row in ((global::app.goal.step.action.list.@this)read.Peek()).Items(Ctx))
            step.Code.Add((global::app.goal.step.action.@this)row.Peek());

        await Assert.That(await step.Cover(Ctx)).IsNotEmpty();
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

    [Test]
    public async Task AListHoldingBoth_FillsInOnlyTheVariable()
    {
        var result = await Run("variable.set(Name=%b%, Value=\"filled\")",
            @"variable.set(Name=%x%, Value=[""\%b%"", ""%b%""])",
            "variable.set(Name=%first%, Value=%x[0]%)", "variable.set(Name=%second%, Value=%x[1]%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("first")).IsEqualTo("%b%");
        await Assert.That(await Held("second")).IsEqualTo("filled");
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
