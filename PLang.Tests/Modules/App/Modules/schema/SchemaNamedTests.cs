namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, rows 45q-45s (decision 41): a schema's file is named by the step itself, never by what a
/// variable holds, wherever in the type the variable stands.</summary>
public class SchemaNamedTests : SchemaFixture
{
    private const string Schema = "{ \"type\": \"object\", \"properties\": { \"n\": { \"type\": \"integer\" } } }";

    // the type as the step writes it, the variable in it, and a value the named schema would take
    public static IEnumerable<(string Type, string Variable, string Value)> Places() =>
    [
        ("{name: \"dict\", schema: {a: \"%t%\"}}", "\"@\"", "{a: {n: 1}}"),
        ("{name: \"dict\", schema: {a: \"%t%.schema.json\"}}", "\"@-stem\"", "{a: {n: 1}}"),
        ("{name: \"dict\", schema: {a: {name: \"list\", kind: \"%t%\"}}}", "\"@\"", "{a: [{n: 1}]}"),
        ("{name: \"dict\", schema: \"%t%\"}", "{a: \"@\"}", "{a: {n: 1}}"),
        ("{name: \"list\", kind: \"%t%\"}", "\"@\"", "[{n: 1}]"),
        ("{name: \"list\", kind: \"%t.kind%\"}", "{kind: \"@\"}", "[{n: 1}]"),
        ("{name: \"list\", kind: {name: \"dict\", schema: {a: \"%t%\"}}}", "\"@\"", "[{a: {n: 1}}]"),
    ];

    // Where the sent name points: beside the goal, above the app (../), and by its full path outside it
    public static IEnumerable<(string Type, string Variable, string Value, string At)> Cases()
        => from place in Places()
           from at in new[] { "beside", "above", "outside" }
           select (place.Type, place.Variable, place.Value, at);

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task S45q_AFileNamedByAVariable_AnywhereInAType_Stops(string type, string variable, string value, string at)
    {
        var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-outside-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(folder);
        // above the app's folder, beside no other test's files
        var above = "above-" + System.Guid.NewGuid().ToString("N")[..8] + ".schema.json";
        var aboveFile = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Dir)!, above);
        try
        {
            // each a file that would work, were it read
            File("named.schema.json", Schema);
            System.IO.File.WriteAllText(aboveFile, Schema);
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "named.schema.json"), Schema);
            var name = at switch
            {
                "beside" => "named.schema.json",
                "above" => "../" + above,
                _ => "/" + System.IO.Path.Combine(folder, "named.schema.json"),
            };

            await Rooted();
            App.TestIdentity();
            // whatever asks anything is heard here, and would be told yes
            var asked = new System.IO.MemoryStream();
            foreach (var actor in new[] { App.actor.list.User, App.actor.list.System })
            {
                actor.Channel.Register(new global::app.channel.type.stream.@this(actor.Channel, global::app.channel.list.@this.Output,
                    asked, global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain", Framed = true });
                actor.Channel.Register(new global::app.channel.type.stream.@this(actor.Channel, global::app.channel.list.@this.Input,
                    new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes("y\ny\ny\n")), global::app.channel.ChannelDirection.Input, ownsStream: true));
            }

            var held = variable.Replace("@-stem", name[..^".schema.json".Length]).Replace("@", name);
            await Succeeds($"variable.set(Name=%t%, Value={held})", $"variable.set(Name=%request%, Value={value})");

            var result = await Run($"variable.set(Name=%form%, Value=%request%, Type={type})");

            await Assert.That(System.Text.Encoding.UTF8.GetString(asked.ToArray())).IsEqualTo("");
            await Assert.That(result.Success).IsFalse().Because("the step should stop");
            await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
            await Assert.That(await IsSet("form")).IsFalse();
        }
        finally
        {
            System.IO.Directory.Delete(folder, true);
            System.IO.File.Delete(aboveFile);
        }
    }

    // ── with a type of plang's in the variable, it is that type ──

    [Test]
    [Arguments("{name: \"dict\", schema: {a: \"%t%\"}}", "\"number\"", "{a: \"3\"}", "form.a")]
    [Arguments("{name: \"dict\", schema: {a: {name: \"list\", kind: \"%t%\"}}}", "\"number\"", "{a: [\"3\"]}", "form.a[0]")]
    [Arguments("{name: \"dict\", schema: \"%t%\"}", "{a: \"number\"}", "{a: \"3\"}", "form.a")]
    [Arguments("{name: \"list\", kind: \"%t%\"}", "\"number\"", "[\"3\"]", "form[0]")]
    [Arguments("{name: \"list\", kind: \"%t.kind%\"}", "{kind: \"number\"}", "[\"3\"]", "form[0]")]
    [Arguments("{name: \"list\", kind: {name: \"dict\", schema: {a: \"%t%\"}}}", "\"number\"", "[{a: \"3\"}]", "form[0].a")]
    public async Task S45q_WithNumberInTheVariable_ItIsANumber(string type, string variable, string value, string at)
    {
        await Succeeds($"variable.set(Name=%t%, Value={variable})", $"variable.set(Name=%request%, Value={value})",
            $"variable.set(Name=%form%, Value=%request%, Type={type})");

        await Assert.That(await Type(at)).StartsWith("number");
    }
}
