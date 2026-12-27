using System.Net;
using System.Net.Http;
using app.module.http.code;

namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, making the value: rows 1-20.</summary>
public class SchemaMakeTests : SchemaFixture
{
    [Test] // 1
    public async Task S01_AllFieldsRight_IsSet()
    {
        await Made($"{{{Sent}, \"phone\": \"5551234\", \"age\": 30}}");

        await Assert.That(await Text("form.name")).IsEqualTo("Jon");
        await Assert.That(await Text("form.age")).IsEqualTo("30");
    }

    [Test] // 2
    public async Task S02_ATextNumber_IsTheNumber()
    {
        await Made($"{{{Sent}, \"age\": \"42\"}}");

        await Assert.That(await Text("form.age")).IsEqualTo("42");
        await Assert.That(await Type("form.age")).StartsWith("number");
    }

    [Test] // 3
    public async Task S03_NotAWholeNumber_IsAProblem_SayingWhatItMustBe()
    {
        await Refused($"{{{Sent}, \"age\": \"sent-abc-7731\"}}", sent: "sent-abc-7731");

        await HasProblem("age", "type");
        await Assert.That((await Problems()).Single().Message).Contains("whole number");
    }

    [Test] // 4
    public async Task S04_AllProblems_AreInOneError()
    {
        await Refused("{\"age\": \"sent-abc-7731\"}", sent: "sent-abc-7731");

        await Assert.That((await Problems()).Count).IsEqualTo(3);
        await HasProblem("name", "required");
        await HasProblem("email", "required");
        await HasProblem("age", "type");
    }

    [Test] // 5
    public async Task S05_ARefusedSet_LeavesTheVariable()
    {
        await Succeeds("variable.set(Name=%form%, Value=\"before\")");

        await Refused("{\"age\": 30}");

        await Assert.That(await Text("form")).IsEqualTo("before");
    }

    [Test] // 5: one never set stays never set
    public async Task S05_ARefusedSet_OfANewVariable_LeavesItNeverSet()
    {
        await Refused("{\"age\": 30}");

        await Assert.That(await IsSet("form")).IsFalse();
    }

    [Test] // 6
    public async Task S06_AFieldTheSchemaDoesntName_IsLeftOut()
    {
        await Made($"{{{Sent}, \"nickname\": \"jj\"}}");

        await Assert.That(await Text("form.count")).IsEqualTo("2");
        await Stops(["output.write(Data=%form.nickname%)"], "nickname");
    }

    [Test] // 7
    public async Task S07_WithNoAdditionalProperties_AnExtraFieldIsAProblem()
    {
        File("strictUser.schema.json", User.Replace("\"required\"", "\"additionalProperties\": false, \"required\""));

        await Refused($"{{{Sent}, \"nickname\": \"sent-nick-7731\"}}", "strictUser.schema.json", "sent-nick-7731");

        await HasProblem("nickname", "additionalProperties");
    }

    [Test] // 8
    public async Task S08_ANullOptionalField_IsAsLeftOut()
    {
        await Made($"{{{Sent}, \"phone\": null}}");

        await Assert.That(await Text("form.count")).IsEqualTo("2");
    }

    [Test] // 9
    public async Task S09_ANullRequiredField_IsMissing()
    {
        await Refused("{\"name\": \"Jon\", \"email\": null}");

        await HasProblem("email", "required");
    }

    [Test] // 10
    public async Task S10_ANullASchemaAllows_IsHeld()
    {
        File("maybe.schema.json", "{\"type\":\"object\",\"properties\":{\"name\":{\"type\":\"string\"},\"phone\":{\"type\":[\"string\",\"null\"]}}}");

        await Made("{\"name\": \"Jon\", \"phone\": null}", "maybe.schema.json");

        await Succeeds("variable.exists(Name=%form.phone%); variable.set(Name=%there%, Value=%!data%)");
        await Assert.That(await Text("there")).IsEqualTo("true");
        await Assert.That(await Text("form.count")).IsEqualTo("2");
    }

    [Test] // 11
    public async Task S11_ANumberForAText_IsTheText()
    {
        await Made("{\"name\": 42, \"email\": \"jon@example.com\"}");

        await Assert.That(await Text("form.name")).IsEqualTo("42");
        await Assert.That(await Type("form.name")).IsEqualTo("text");
    }

    [Test] // 12
    public async Task S12_ADictForAText_IsAProblem()
    {
        await Refused("{\"name\": {\"first\": \"sent-dict-7731\"}, \"email\": \"jon@example.com\"}", sent: "sent-dict-7731");

        await HasProblem("name", "type");
    }

    [Test] // 13
    public async Task S13_AProblemInsideAnAddress_NamesItsPath()
    {
        await Refused("{\"address\": {\"street\": {\"n\": \"sent-street-7731\"}}}", "shipping.schema.json", "sent-street-7731");

        await HasProblem("address.street", "type");
    }

    [Test] // 14
    public async Task S14_AProblemInAListInside_NamesItsRow()
    {
        await Refused("{\"id\": 1, \"items\": [{\"count\": 1}, {\"count\": 2}, {\"name\": \"x\"}]}", "order.schema.json");

        await HasProblem("items[2].count", "required");
    }

    [Test] // 15
    public async Task S15_AListOfASchema_NamesTheWrongRowOnly()
    {
        await Refused("[{\"id\": 1}, {\"id\": \"sent-id-7731\"}]", Orders, "sent-id-7731");

        var problems = await Problems();
        await Assert.That(problems.Count).IsEqualTo(1);
        await Assert.That(problems[0].Field).IsEqualTo("[1].id");
    }

    [Test] // 16
    [Arguments("42.0", "42")]
    [Arguments("1766577600000", "1766577600000")]
    public async Task S16_AnInteger_TakesAWholeNumber(string sent, string made)
    {
        await Made($"{{{Sent}, \"age\": {sent}}}");

        await Assert.That(await Text("form.age")).IsEqualTo(made);
    }

    [Test] // 16
    public async Task S16_AnInteger_RefusesAFraction()
    {
        await Refused($"{{{Sent}, \"age\": 42.5}}");

        await HasProblem("age", "type");
    }

    [Test] // 17: a json text (a dict is every other row)
    public async Task S17_AJsonText_IsMade()
    {
        await Made($"\"{{{Sent.Replace("\"", "\\\"")}, \\\"age\\\": 30}}\"");

        await Assert.That(await Text("form.age")).IsEqualTo("30");
        await Assert.That(await Text("form.name")).IsEqualTo("Jon");
    }

    private sealed class Answer(string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") });
    }

    [Test] // 17: an http answer not yet read
    public async Task S17_AnHttpAnswer_IsMade()
    {
        App.Code.Register<IHttp>(new Default(new Answer($"{{{Sent}, \"age\": \"30\"}}")) { Name = "answer" });
        App.Code.SetDefault<IHttp>("answer");

        await Succeeds("http.request(Url=\"http://api.test/user\", Unsigned=true)", "variable.set(Name=%request%, Value=%!data%)",
            "variable.set(Name=%form%, Value=%request%, Type=\"createUser.schema.json\")");

        await Assert.That(await Text("form.age")).IsEqualTo("30");
    }

    [Test] // 18a: broken json not read before the set: the read's own error, and the variable as it was (decision 28)
    [Arguments("\"dict\"")]
    [Arguments("\"createUser.schema.json\"")]
    public async Task S18a_AnHttpAnswerOfBrokenJson_GivesTheReadsError(string type)
    {
        App.Code.Register<IHttp>(new Default(new Answer("{\"name\": \"sent-broken-7731\" broken")) { Name = "answer" });
        App.Code.SetDefault<IHttp>("answer");
        await Succeeds("variable.set(Name=%form%, Value=\"before\")",
            "http.request(Url=\"http://api.test/user\", Unsigned=true); variable.set(Name=%request%, Value=%!data%)");

        var result = await Run($"variable.set(Name=%form%, Value=%request%, Type={type})");

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Assert.That(result.Error!.Key).IsEqualTo("MaterializeFailed").Because(result.Error.Message);
        await Assert.That(result.Error.ToString()).DoesNotContain("sent-broken-7731");
        await Assert.That(await Text("form")).IsEqualTo("before");
    }

    [Test] // 18
    [Arguments("\"sent-not-json-7731\"")]
    [Arguments("[\"sent-list-7731\"]")]
    public async Task S18_NoDictAtAll_IsOneProblem_WithNoField(string value)
    {
        await Refused(value, sent: ["sent-not-json-7731", "sent-list-7731"]);

        var problems = await Problems();
        await Assert.That(problems.Count).IsEqualTo(1);
        await Assert.That(problems[0].Field).IsEqualTo("");
    }

    [Test] // 19
    public async Task S19_TheValueItCameFrom_IsAsItWas()
    {
        await Made($"{{{Sent}, \"age\": \"42\", \"nickname\": \"jj\"}}");

        await Assert.That(await Type("request.age")).IsEqualTo("text");
        await Assert.That(await Text("request.nickname")).IsEqualTo("jj");
        await Assert.That(await Type("request")).IsEqualTo("dict");
    }

    [Test] // 20
    public async Task S20_ManyProblems_AreCutAt100_AndItSaysThereAreMore()
    {
        var rows = string.Join(", ", Enumerable.Repeat("{\"id\": \"x\"}", 500));

        await Refused($"[{rows}]", Orders);

        await Assert.That((await Problems()).Count).IsEqualTo(100);
        await Assert.That(await Text("message")).Contains("more");
    }

    [Test] // 4b: it was sent, so it isn't also "is required": refused by its type, or by a rule of its own
    [Arguments("{\"type\": \"integer\"}", "\"sent-7731\"", "type")]
    [Arguments("{\"type\": \"integer\", \"minimum\": 18}", "5", "minimum")]
    public async Task S04b_ARequiredFieldSentAndRefused_IsOneProblem(string field, string value, string rule)
    {
        File("aged.schema.json", "{ \"type\": \"object\", \"required\": [\"age\"], \"properties\": { \"age\": " + field + " } }");

        await Refused($"{{age: {value}}}", "aged.schema.json");

        await HasProblem("age", rule);
        await Assert.That((await Problems()).Count).IsEqualTo(1);
    }

    [Test] // mine: a value already of one schema is checked again for another
    public async Task Mine_ASchemaValueSetAsAnotherSchema_IsCheckedByIt()
    {
        File("withPhone.schema.json", User.Replace("[\"name\", \"email\"]", "[\"name\", \"phone\"]"));
        await Made($"{{{Sent}}}");

        await Stops(["variable.set(Name=%other%, Value=%form%, Type=\"withPhone.schema.json\")"], "phone");
    }
}
