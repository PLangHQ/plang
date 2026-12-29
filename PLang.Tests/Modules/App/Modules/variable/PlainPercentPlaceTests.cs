namespace PLang.Tests.App.Modules.variable;

/// <summary>
/// Where a <c>\</c> before a <c>%</c> stands decides what it says: at a variable's closing <c>%</c>, in a json file's
/// characters, in an answer the build checks, in a value that came from outside.
/// </summary>
public class PlainPercentPlaceTests : NeverSetFixture
{
    [Test]
    [Arguments(@"20%off\%", "")]
    [Arguments(@"%off\% x%", "")]
    // a quote inside a variable has its own \
    [Arguments(@"%name.replace(""\%"", """")%", @"%name.replace(""\%"", """")%")]
    [Arguments(@"%a%\%b%", "%a%")]
    public async Task APlainPercent_ClosesNoVariable(string text, string variables)
    {
        var parser = new global::app.type.item.variable.parser.@this(text, App.type.list);

        await Assert.That(string.Join(",", parser.Variable.Select(v => v.Text))).IsEqualTo(variables);
    }

    // the text in the json, each \ as json writes it, and what it is with its variables filled in
    [Test]
    [Arguments(@"C:\\\\%name%", @"C:\Anna")]
    [Arguments(@"\\%name% %name%", "%name% Anna")]
    [Arguments(@"\\\\\\%name% %name%", @"\%name% Anna")]
    [Arguments(@"a\\b %name%", @"a\b Anna")]
    public async Task AJsonFilesBackslashes_AreCountedAsItsTextHasThem(string written, string filled)
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "t.json"), "{\"k\": \"" + written + "\"}");

        var result = await Run("variable.set(Name=%name%, Value=\"Anna\")",
            "file.read(Path=\"t.json\", Template=\"plang\"); variable.set(Name=%x%, Value=%!data%)",
            "variable.set(Name=%y%, Value=%x.k%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("y")).IsEqualTo(filled);
    }

    // ---- a file read with its variables filled in, written out as it is ----

    [Test]
    [Arguments("t.txt", @"Hi %name%, 100\% \\%name%", @"Hi Anna, 100% \Anna")]
    [Arguments("t.txt", @"100\% C:\\%", @"100% C:\%")]
    [Arguments("t.txt", @"a\b 5", @"a\b 5")]
    [Arguments("t.json", @"{ ""k"": ""%name%"" }", @"{""k"":""Anna""}")]
    [Arguments("t.json", @"{ ""k"": 1 }", @"{ ""k"": 1 }")]
    [Arguments("t.md", "# %name%", "# Anna")]    [Arguments("t.xml", "<a>%name%</a>", "<a>Anna</a>")]
    [Arguments("t.html", @"<b style=""width:50\%"">%name%</b>", @"<b style=""width:50%"">Anna</b>")]
    public async Task ATemplateFile_WrittenOutOrSaved_IsItsTextFilledIn(string name, string content, string filled)
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, name), content);
        Listen();

        var result = await Run("variable.set(Name=%name%, Value=\"Anna\")",
            $"file.read(Path=\"{name}\", Template=\"plang\"); variable.set(Name=%x%, Value=%!data%)",
            "output.write(Data=%x%)", "file.save(Path=\"other.txt\", Value=%x%)", "file.save(Path=\"other.txt\", Value=%x%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output.TrimEnd()).IsEqualTo(filled);
        await Assert.That(System.IO.File.ReadAllText(System.IO.Path.Combine(Dir, "other.txt")).TrimEnd()).IsEqualTo(filled);
    }

    // what a variable held is no template: its own %other% stays
    [Test]
    [Arguments("t.csv", "a,b\n%name%,50\\%", "rows: %x.rows%", @"rows: [{""a"":""%other%"",""b"":""50%""}]")]
    [Arguments("t.html", @"<b style=""width:50\%"">%name%</b>", "%x%", @"<b style=""width:50%"">%other%</b>")]
    [Arguments("t.xml", "<a>%name%</a>", "%x%", "<a>%other%</a>")]
    [Arguments("t.txt", "Hi %name%", "%x%", "Hi %other%")]
    public async Task ATemplateFile_Used_IsReadFromItsTextFilledIn(string name, string content, string use, string expected)
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, name), content);

        var result = await Run("variable.set(Name=%other%, Value=\"no\")", "variable.set(Name=%name%, Value=\"\\%other\\%\")",
            $"file.read(Path=\"{name}\", Template=\"plang\"); variable.set(Name=%x%, Value=%!data%)", $"variable.set(Name=%y%, Value=\"{use}\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("y")).IsEqualTo(expected);
    }

    // a csv filled in is its table, and a table is written out as its rows
    [Test]
    public async Task ATemplateCsv_WrittenOut_IsItsRowsFilledIn()
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "t.csv"), "a,b\n%name%,2");
        Listen();

        var result = await Run("variable.set(Name=%name%, Value=\"Anna\")",
            "file.read(Path=\"t.csv\", Template=\"plang\"); variable.set(Name=%x%, Value=%!data%)",
            "output.write(Data=%x%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output.TrimEnd()).IsEqualTo(@"[{""a"":""Anna"",""b"":""2""}]");
    }

    [Test]
    public async Task ATemplateFile_NamingWhatIsNotSet_StopsTheWrite()
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "t.txt"), "Hi %missing%");
        Listen();

        var result = await Run("file.read(Path=\"t.txt\", Template=\"plang\"); variable.set(Name=%x%, Value=%!data%)", "output.write(Data=%x%)");

        await Assert.That(result.Error!.Message).Contains("%missing%");
    }

    // bytes that are no text hold nothing to fill in, whatever their characters
    [Test]
    [Arguments("zip")]
    [Arguments("xlsx")]
    [Arguments("png")]
    public async Task ATemplateFileOfBytes_StaysItsBytes(string extension)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(@"PK %name% \%");
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Dir, "t." + extension), bytes);

        var result = await Run("variable.set(Name=%name%, Value=\"Anna\")",
            $"file.read(Path=\"t.{extension}\", Template=\"plang\"); variable.set(Name=%x%, Value=%!data%)", $"file.save(Path=\"other.{extension}\", Value=%x%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(System.IO.File.ReadAllBytes(System.IO.Path.Combine(Dir, "other." + extension))).IsEquivalentTo(bytes);
    }

    // a dump shows where the file is, and reads nothing
    [Test]
    public async Task ATemplateFile_InADump_IsNotRead()
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "t.txt"), "Hi %name%");
        var file = new global::app.type.item.file.@this(global::app.type.item.path.@this.Resolve("t.txt", Ctx), Ctx,
            new global::app.type.item.template.kind.plang.@this());
        var writer = new global::app.type.item.text.Writer((await Ctx.Setting.Get<global::app.setting.@this>()).Culture,
            global::app.View.Debug, Ctx);

        await file.Output(writer);

        await Assert.That(file.IsLoaded).IsFalse();
        await Assert.That(writer.Answer(App.type.list["text"]).ToString()!).Contains("t.txt");
    }

    // the step gives the text in two pieces, the answer in one: what is judged is what stands between the variables
    [Test]
    public async Task AnAnswersText_IsCutWhereItsVariableStands()
    {
        var step = new global::app.goal.step.@this(App.type.list) { Text = @"set %x% = ""\%name% is "" + %name%" };
        var read = await new global::app.goal.step.action.formal.Reader(step, App.module)
            .Read(@"variable.set(Name=%x%, Value=""\%name% is %name%"")", Ctx);
        await read.IsSuccess();
        foreach (var row in ((global::app.goal.step.action.list.@this)read.Peek()).Items(Ctx))
            step.Code.Add((global::app.goal.step.action.@this)row.Peek());

        await Assert.That(string.Join("\n", await step.Cover(Ctx))).IsEqualTo("");
    }

    private async Task<global::app.goal.step.@this> Step(string text, string answer)
    {
        var step = new global::app.goal.step.@this(App.type.list) { Text = text };
        var read = await new global::app.goal.step.action.formal.Reader(step, App.module).Read(answer, Ctx);
        await read.IsSuccess();
        foreach (var row in ((global::app.goal.step.action.list.@this)read.Peek()).Items(Ctx))
            step.Code.Add((global::app.goal.step.action.@this)row.Peek());
        return step;
    }

    [Test]
    [Arguments(@"set %x% = ""100\% sure""", @"""100\% sure""")]
    [Arguments(@"set %x% = '\%apple\%'", @"""\%apple\%""")]
    [Arguments(@"set %x% = '\%%name%\%'", @"""\%%name%\%""")]
    [Arguments(@"set %x% = \%apple\%", @"""\%apple\%""")]
    [Arguments(@"set %x% = ""a\nb \% c""", @"""a\nb \% c""")]
    [Arguments(@"set %x% = ""100% sure""", @"""100% sure""")]
    public async Task ARightAnswer_IsTaken(string text, string value)
    {
        var step = await Step(text, $"variable.set(Name=%x%, Value={value})");

        await Assert.That(string.Join("\n", await step.Cover(Ctx))).IsEqualTo("");
    }

    [Test]
    [Arguments(@"set %x% = ""\% off""", @"""\\% off""")]
    [Arguments(@"set %x% = ""100\% sure""", @"""100\\% sure""")]
    [Arguments(@"set %x% = '\%%name%\%'", @"""\\%%name%\\%""")]
    public async Task AnAnswerThatDoublesTheBackslash_IsRefused(string text, string value)
    {
        var step = await Step(text, $"variable.set(Name=%x%, Value={value})");

        await Assert.That(string.Join("\n", await step.Cover(Ctx))).Contains("doubles its backslashes");
    }

    // a plain text with a variable's letters that the step doesn't write is invented, as any other is
    [Test]
    public async Task AnInventedPlainText_IsRefused()
    {
        var step = await Step("write out what the shop sells", @"output.write(Data=""\%apple\%"")");

        await Assert.That(string.Join("\n", await step.Cover(Ctx))).Contains("your answer writes \"%apple%\"");
    }

    // ---- a value written in formal reads back as itself ----

    [Test]
    [Arguments(@"file.read(Path=""a\%b%.txt"")")]
    [Arguments(@"file.read(Path=""a%b%\%c%.txt"")")]
    [Arguments(@"variable.set(Name=%x%, Value=[""\%b%"", ""%b%"", ""\% off""])")]
    [Arguments(@"variable.set(Name=%x%, Value=[""\%b\%"", ""100% sure""])")]
    [Arguments(@"variable.set(Name=%x%, Value={k: ""\%b\%"", ""\%key"": 1})")]
    [Arguments(@"goal.call(Name=""Show"", Parameter=[{a: text = ""\%b\%""}, {c: text = ""\%%b%""}])")]
    [Arguments(@"variable.set(Name=%x%, Value=""C:\\%b% \\\%c%"")")]
    public async Task AnAction_ReadsBackAsItself(string formal)
    {
        var step = new global::app.goal.step.@this(App.type.list) { Text = formal };
        var reader = new global::app.goal.step.action.formal.Reader(step, App.module);

        var first = await Lines(reader, formal);
        var second = await Lines(reader, first.Formal);

        await Assert.That(second.Formal).IsEqualTo(first.Formal);
        await Assert.That(second.Pr).IsEqualTo(first.Pr);
    }

    // the action as formal writes it, and as its .pr does
    private async Task<(string Formal, string Pr)> Lines(global::app.goal.step.action.formal.Reader reader, string formal)
    {
        var read = await reader.Read(formal, Ctx);
        await read.IsSuccess();
        var action = ((global::app.goal.step.action.list.@this)read.Peek()).Items(Ctx).First().Peek();
        var writer = new global::app.goal.step.action.formal.Writer(Ctx);
        await action.Output(writer);
        using var ms = new System.IO.MemoryStream();
        using (var utf8 = new System.Text.Json.Utf8JsonWriter(ms))
            await action.Output(new global::app.type.item.kind.json.Writer(utf8, global::app.View.Store, Ctx));
        return (writer.ToString(), System.Text.Encoding.UTF8.GetString(ms.ToArray()));
    }

    [Test]
    public async Task ABackslashThatSaysNothing_IsTheReadersError()
    {
        var step = new global::app.goal.step.@this(App.type.list) { Text = "x" };

        var read = await new global::app.goal.step.action.formal.Reader(step, App.module).Read(@"output.write(Data=""\d"")", Ctx);

        await Assert.That(read.Error!.Key).IsEqualTo("FormalInvalid");
    }

    // ---- a list ----

    [Test]
    [Arguments(@"[""\%b%"", ""%b%"", ""\% off""]", "%b%|filled|% off")]
    [Arguments(@"[""\%b%"", ""100\% sure""]", "%b%|100% sure")]
    [Arguments(@"[[""\%b%""], ""%b%""]", "[\"%b%\"]|filled")]
    public async Task AList_FillsInOnlyItsVariables(string list, string rows)
    {
        var result = await Run("variable.set(Name=%b%, Value=\"filled\")", $"variable.set(Name=%x%, Value={list})",
            "variable.set(Name=%a%, Value=%x[0]%)", "variable.set(Name=%c%, Value=%x[1]%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        var value = (global::app.type.item.list.@this)(await (await Ctx.Variable.Get("x")).Value())!;
        var texts = new List<string>();
        foreach (var row in value.Items(Ctx))
        {
            var writer = new global::app.type.item.text.Writer((await Ctx.Setting.Get<global::app.setting.@this>()).Culture, global::app.View.Out, Ctx);
            await row.Output(writer);
            texts.Add(writer.Answer(App.type.list["text"]).ToString()!);
        }
        await Assert.That(string.Join("|", texts)).IsEqualTo(rows);
    }

    [Test]
    public async Task AMarkedTextFromOutside_IsATemplateWithNoVariables()
    {
        var type = App.type.list[new global::app.type.@this("text", null, false,
            new global::app.type.item.template.kind.plang.@this()), Ctx];
        var data = new global::app.data.@this("x", new global::app.type.item.source(@"50\% of \\%name%", type), context: Ctx);

        await Assert.That((await data.Value())?.ToString()).IsEqualTo(@"50% of \%name%");
    }
}
