namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 8 row 15: a built goal holds no row whose type is a schema's file. The step's own file is named
/// in the row's value, which the build reads; a row typed by the file is refused when the goal is read.</summary>
public class SchemaBuiltGoalTests : System.IAsyncDisposable
{
    private readonly string _root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "builtgoal-" + System.Guid.NewGuid().ToString("N")[..8]);
    private readonly global::app.@this _app;

    public SchemaBuiltGoalTests()
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_root, ".build"));
        System.IO.File.WriteAllText(System.IO.Path.Combine(_root, "review.schema.json"),
            """{ "type": "object", "properties": { "score": { "type": "integer" } } }""");
        _app = global::PLang.Tests.Parent.App(_root).Testing();
    }

    public async System.Threading.Tasks.ValueTask DisposeAsync() => await _app.DisposeAsync();

    // a built goal of one step, its one row of `type`, with a value or without one
    private async Task<global::app.data.@this> Load(string type, string value)
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(_root, ".build", "start.pr"),
            "{\"name\":\"Start\",\"path\":\"/start.goal\",\"step\":[{\"index\":0,\"text\":\"a\",\"code\":[{\"module\":\"output\",\"name\":\"write\","
            + "\"property\":[{\"name\":\"Data\",\"type\":" + type + value + "}]}]}]}");
        return await _app.goal.Load("/start.goal");
    }

    [Test]
    [Arguments("""{"name":"review.schema.json"}""", "")]
    [Arguments("""{"name":"review.schema.json"}""", ",\"value\":{\"score\":1}")]
    [Arguments("""{"name":"list","kind":"review.schema.json"}""", "")]
    [Arguments("""{"name":"list","kind":"review.schema.json"}""", ",\"value\":[{\"score\":1}]")]
    public async Task S815_ARowTypedByASchemasFile_IsRefused_WhenTheGoalIsRead(string type, string value)
    {
        var loaded = await Load(type, value);

        await Assert.That(loaded.Success).IsFalse().Because("a row's type can't be a schema's file");
        await Assert.That(loaded.Error!.Key).IsNotEqualTo("ServiceError").Because(loaded.Error.Message);
        await Assert.That(loaded.Error.Message).Contains("review.schema.json").And.Contains("type");
    }

    [Test] // the same goal with a plain type loads: what is refused above is the file, not the goal's shape
    [Arguments("""{"name":"dict"}""", "")]
    [Arguments("""{"name":"dict"}""", ",\"value\":{\"score\":1}")]
    [Arguments("""{"name":"list","kind":"number"}""", ",\"value\":[1]")]
    public async Task S815_ARowOfAPlainType_Loads(string type, string value)
    {
        var loaded = await Load(type, value);

        await loaded.IsSuccess();
    }
}
