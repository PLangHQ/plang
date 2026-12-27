namespace PLang.Tests.App.Modules.schema;

/// <summary>schema test.md row 29 (212), at the run: the field an option adds is read and written, and a name no option
/// has stops the step.</summary>
public class SchemaOptionRunTests : SchemaFixture
{
    private async Task<SchemaOptionShapes.Shape> Form(string name)
    {
        var shape = SchemaOptionShapes.All[name];
        File("base.schema.json", SchemaOptionShapes.Base);
        File("option.schema.json", shape.File);
        await Ctx.Variable.Set("request", shape.Data);
        await Succeeds("variable.set(Name=%form%, Value=%request%, Type=\"option.schema.json\")");
        return shape;
    }

    [Test]
    [MethodDataSource(typeof(SchemaOptionShapes), nameof(SchemaOptionShapes.Names))]
    public async Task S829_TheFieldAnOptionAdds_IsReadAndWritten(string name)
    {
        var shape = await Form(name);
        Listen();

        await Succeeds($"output.write(Data=\"<{shape.Added}>\")",
            $"variable.set(Name={shape.Added}, Value=\"5500\")", $"output.write(Data=\"<{shape.Added}>\")");

        await Assert.That(Output).Contains($"<{shape.Value}>").And.Contains("<5500>");
    }

    [Test]
    [MethodDataSource(typeof(SchemaOptionShapes), nameof(SchemaOptionShapes.Names))]
    public async Task S829_ANameNoOptionHas_StopsTheStep(string name)
    {
        var shape = await Form(name);

        var result = await Run($"output.write(Data={shape.Nothing})");

        await Assert.That(result.Success).IsFalse().Because($"nothing names {shape.Nothing}");
        await Assert.That(result.Error!.Message).Contains("nope");
    }
}
