namespace PLang.Tests.App.Modules.file;

/// <summary>A value in plang's own form whose type makes nothing of it is an error that names the type, never an empty
/// value: who reads it is told.</summary>
public class MadeOfNothingTests : schema.SchemaFixture
{
    private static readonly string[] Values = ["{\"zz\": 1}", "\"zz\"", "[1]", "7", "true"];

    private async Task<global::app.data.@this> Back(string type, string value, global::app.View view)
        => await App.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(
            $"{{\"@schema\":\"data\",\"type\":{type},\"value\":{value}}}"), Ctx, view);

    public static IEnumerable<(string type, string value)> Refused() =>
    [
        ("file", "{\"total\": 5}"), ("file", "\"hello\""), ("file", "[1]"), ("file", "7"),
        ("url", "{\"total\": 5}"), ("url", "\"hello\""), ("directory", "{\"total\": 5}"), ("directory", "\"/\""),
        ("bool", "\"zz\""), ("bool", "{\"zz\": 1}"), ("bool", "7"), ("number", "\"zz\""), ("code.dll", "\"zz\""),
        ("process", "[1]"), ("window", "[1]"), ("identity", "[1]"),
    ];

    [Test]
    [MethodDataSource(nameof(Refused))]
    public async Task AValueItsTypeMakesNothingOf_IsAnErrorNamingTheType(string type, string value)
    {
        var back = await Back($"{{\"name\":\"{type}\"}}", value, global::app.View.Store);

        await back.Value();

        await Assert.That(back.Success).IsFalse();
        await Assert.That(back.Error!.Message).Contains(type);
        await Assert.That(back.Error.Status.Code.ToInt32()).IsEqualTo(400);
    }

    // a step that reads a field of it stops on the same error, not on an empty value
    [Test]
    public async Task AStepThatReadsAFieldOfIt_StopsOnTheTypesError()
    {
        await Ctx.Variable.Set("back", await Back("{\"name\":\"file\",\"kind\":\"json\"}", "{\"total\": 5}", global::app.View.Store));

        await Stops(["variable.set(Name=%x%, Value=%back.total%)"], "file");
    }

    // No type plang holds answers a value it makes nothing of as an empty one. A bare setting is a node that holds no
    // record: it reads as not there.
    [Test]
    public async Task NoType_AnswersAValueItMakesNothingOf_AsEmpty()
    {
        var wrong = new List<string>();
        foreach (var type in App.type.list.Items(Ctx).Select(row => ((global::app.type.@this)row.Peek()).Name).Distinct())
        {
            if (type is "setting" or "null") continue;
            foreach (var value in Values)
            {
                var back = await Back($"{{\"name\":\"{type}\"}}", value, global::app.View.Store);
                try
                {
                    if (await back.Value() is { IsNull: true } && back.Success) wrong.Add($"{type} of {value} is empty");
                }
                catch (global::app.error.AppException) { }
                catch (System.Exception thrown) { wrong.Add($"{type} of {value}: {thrown.GetType().Name}"); }
            }
        }

        await Assert.That(string.Join("\n", wrong)).IsEqualTo("");
    }

    // what holds nothing is still empty
    [Test]
    [Arguments("bool", "null")]
    [Arguments("number", "null")]
    [Arguments("file", "null")]
    [Arguments("bool", "\"\"")]
    [Arguments("number", "\"\"")]
    public async Task ANull_IsStillEmpty(string type, string value)
    {
        var back = await Back($"{{\"name\":\"{type}\"}}", value, global::app.View.Store);

        await Assert.That((await back.Value())!.IsNull).IsTrue();
        await Assert.That(back.Success).IsTrue().Because(Why(back));
    }
}
