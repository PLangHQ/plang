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

    // the step gives the text in two pieces, the answer in one: what is judged is what stands between the variables
    [Test]
    public async Task AnAnswersText_IsCutWhereItsVariableStands()
    {
        var step = new global::app.goal.step.@this(App.type.list) { Text = @"set %x% = ""\%name% is "" + %name%" };
        var read = await new global::app.goal.step.action.formal.Reader(step, App.module)
            .Read(@"variable.set(Name=%x%, Value=""\\%name% is %name%"")", Ctx);
        await read.IsSuccess();
        foreach (var row in ((global::app.goal.step.action.list.@this)read.Peek()).Items(Ctx))
            step.Code.Add((global::app.goal.step.action.@this)row.Peek());

        await Assert.That(string.Join("\n", await step.Cover(Ctx))).IsEqualTo("");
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
