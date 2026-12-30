namespace PLang.Tests.Js;

/// <summary>The browser writes, plang reads: the values the page made are the values plang has.</summary>
[ParallelLimiter<Browsers>]
public class WriteTests : IAsyncDisposable
{
    private readonly global::app.@this _app = global::PLang.Tests.Parent.App("/app").Testing();
    private Page _page = null!;

    [Before(Test)]
    public async Task Open() => _page = await Page.Open();

    public async ValueTask DisposeAsync()
    {
        if (_page != null) await _page.DisposeAsync();
        await _app.DisposeAsync();
    }

    private global::app.actor.context.@this Context => _app.actor.list.User.Context;

    // plang's read of what the page wrote of the JavaScript value `js`
    private async Task<(string type, string value)> Made(string js)
    {
        var wire = await _page.Text($"return await plang.write(plang.app.actor.user.context.ok({js}))");
        var read = await Context.Read(wire);
        var value = await read.Plain();
        return (read.Type!.Name, value);
    }

    [Test]
    [Arguments("'héllo þú 😀 + < > & \\' \"'", "text", "héllo þú 😀 + < > & ' \"")]
    [Arguments("42", "number", "42")]
    [Arguments("-1.5", "number", "-1.5")]
    [Arguments("true", "bool", "true")]
    [Arguments("false", "bool", "false")]
    [Arguments("null", "null", "null")]
    public async Task AValue_IsReadByPlang_AsWhatItIs(string js, string type, string value)
    {
        var made = await Made(js);
        await Assert.That(made.type).IsEqualTo(type);
        await Assert.That(made.value.ToLowerInvariant()).IsEqualTo(value.ToLowerInvariant());
    }

    [Test]
    public async Task AnObjectWithAnArray_IsADictWithAList()
    {
        var made = await Made("{ name: 'Jón', address: { zip: 101, street: null }, tag: ['a', 2, true] }");
        await Assert.That(made.type).IsEqualTo("dict");
        await Assert.That(made.value.ToLowerInvariant()).IsEqualTo("{name:jón,address:{zip:101,street:null},tag:[a,2,true]}");
    }

    [Test]
    [Arguments("9223372036854775807n", "9223372036854775807")]
    [Arguments("9007199254740993n", "9007199254740993")]
    [Arguments("123456789012345678901234567890n", "123456789012345678901234567890")]
    public async Task ALargeNumber_ReachesPlang_WithEveryDigit(string js, string digits)
    {
        var made = await Made(js);
        await Assert.That(made.type).IsEqualTo("number");
        await Assert.That(made.value).IsEqualTo(digits);
    }

    // between actors a Data's name is no part of what crosses: its receiver names it
    [Test]
    public async Task WhatIsWritten_SaysNoName()
    {
        var wire = await _page.Text("return await plang.write(plang.app.actor.user.context.ok({ a: 1 }))");
        await Assert.That(System.Text.Json.Nodes.JsonNode.Parse(wire)!.AsObject().ContainsKey("name")).IsFalse();
    }

    [Test]
    public async Task AValueThatIsAlreadyPlangs_IsItself_AndNoNull()
    {
        var holds = await _page.Holds("""
            const context = plang.app.actor.user.context;
            const text = await context.ok('x').value();
            return await context.ok(text).value() === text && plang.app.type.get('null').create(text, context) === null;
            """);
        await Assert.That(holds).IsTrue();
    }
}
