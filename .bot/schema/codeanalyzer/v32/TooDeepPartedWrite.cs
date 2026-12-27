namespace PLang.Tests.App.Modules.schema;

// Throwaway: security v13's case (a too-deep value written through a schema with parts).
public class ZzSecurityTests : SchemaFixture
{
    private global::app.type.item.@this Sends(string json) => (global::app.type.item.@this)Ctx.Json.Parse(
        System.Text.Json.JsonDocument.Parse(json, new System.Text.Json.JsonDocumentOptions { MaxDepth = 512 }).RootElement.Clone())!;

    [Test]
    public async Task One()
    {
        var said = new List<string>();
        var at = 0;
        foreach (var nots in new[] { 34, 44, 54 })
            foreach (var deep in new[] { 30, 45, 58 })
            {
                var next = "{\"$ref\":\"n" + at + ".schema.json\"}";
                for (var i = 0; i < nots; i++) next = "{\"not\":" + next + "}";
                File($"n{at}.schema.json", "{\"type\":\"object\",\"properties\":{\"next\":" + next + ",\"s\":{\"type\":\"string\",\"format\":\"sensitive\"}}}");
                var node = "{\"$ref\":\"n" + at + ".schema.json\"}";
                File($"p{at}.schema.json", "{\"type\":\"object\",\"properties\":{\"k\":{\"type\":\"string\"},\"f\":" + node + "},\"if\":{\"properties\":{\"k\":{\"const\":\"a\"}},\"required\":[\"k\"]},\"then\":{\"properties\":{\"f\":" + node + "}}}");
                var value = string.Concat(Enumerable.Repeat("{\"next\":", deep)) + "{\"s\":\"made-up-secret-1\",\"next\":5}" + new string('}', deep);
                await Ctx.Variable.Set("b", Sends("{\"f\":" + value + "}"));
                await Succeeds($"variable.set(Name=%x%, Value={{k: \"a\"}}, Type=\"p{at}.schema.json\")");
                var result = await Run("variable.set(Name=%x.f%, Value=%b.f%)");
                var message = result.Error?.Message ?? "TAKEN";
                said.Add($"not^{nots}, {deep} deep: {(message.Length > 90 ? message[..30] + " ... " + message[^50..] : message)}");
                System.IO.File.WriteAllLines(System.Environment.GetEnvironmentVariable("ZZ_OUT")!, said);
                at++;
            }
    }
}
