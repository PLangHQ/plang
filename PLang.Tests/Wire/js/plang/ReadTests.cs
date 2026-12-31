using System.Numerics;
using System.Text.Json;
using Number = app.type.item.number.@this;

namespace PLang.Tests.Js;

/// <summary>
/// plang writes, the browser reads: every value and type is what plang had, and what the browser writes of what it read
/// says the same.
/// </summary>
[ParallelLimiter<Browsers>]
public class ReadTests : IAsyncDisposable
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

    private Data Of(object? value) => new("", value, context: Context);

    // the page reads plang's writing: what it says of it, and its own writing of it, which says the same
    private async Task<(string said, string written)> Read(Data data, string say)
    {
        var wire = await data.Written(global::app.View.Out);
        var answer = await _page.Evaluate($$"""
            const data = plang.read(a0);
            const value = await data.value();
            if (!data.success) return { said: 'failed: ' + data.error.message, written: '' };
            const said = String(await (async () => { {{say}} })());
            return { said, written: await plang.write(data) };
            """, wire);
        var written = answer.GetProperty("written").GetString()!;
        if (written.Length > 0)
            await Assert.That(Wire.Same(wire, written)).IsTrue().Because($"plang wrote {wire}, the page {written}");
        return (answer.GetProperty("said").GetString()!, written);
    }

    [Test]
    public async Task AText_IsReadAsText_EveryCharacter()
    {
        var (said, _) = await Read(Of("héllo þú 😀 + < > & ' \" \\ \n"), "return data.type.name + '|' + await plang.say(data)");
        await Assert.That(said).IsEqualTo("text|héllo þú 😀 + < > & ' \" \\ \n");
    }

    [Test]
    public async Task AWholeNumber_IsReadAsANumberOfItsKind()
    {
        var (said, _) = await Read(Of((Number)42L), "return data.type.name + '|' + data.type.kind.name + '|' + await plang.say(data)");
        await Assert.That(said).IsEqualTo("number|long|42");
    }

    [Test]
    public async Task ADecimal_KeepsItsDigits()
    {
        var (said, _) = await Read(Of((Number)19.99m), "return data.type.kind.name + '|' + await plang.say(data)");
        await Assert.That(said).IsEqualTo("decimal|19.99");
    }

    [Test]
    [Arguments(true, "bool|true")]
    [Arguments(false, "bool|false")]
    public async Task ABool_IsReadAsBool(bool value, string expected)
    {
        var (said, _) = await Read(Of(value), "return data.type.name + '|' + await plang.say(data)");
        await Assert.That(said).IsEqualTo(expected);
    }

    [Test]
    public async Task ANull_IsReadAsNull()
    {
        var (said, _) = await Read(Of(null), "return data.type.name + '|' + data.success");
        await Assert.That(said).IsEqualTo("null|true");
    }

    [Test]
    public async Task ADictOfADictAndAList_IsReadToItsLeaves()
    {
        var data = Of(new Dictionary<string, object?>
        {
            ["name"] = "Jón",
            ["address"] = new Dictionary<string, object?> { ["zip"] = 101L, ["street"] = null },
            ["tag"] = new List<object?> { "a", 2L, true },
        });
        var (said, _) = await Read(data, """
            const address = await value.get('address').value();
            const tag = value.get('tag');
            const tags = await tag.value();
            return [data.type.name, await plang.say(value.get('name')), await plang.say(address.get('zip')),
                address.get('street').type.name, tag.type.name,
                await plang.say(tags.at(0)), await plang.say(tags.at(1)), await plang.say(tags.at(2))].join('|')
            """);
        await Assert.That(said).IsEqualTo("dict|Jón|101|null|list|a|2|true");
    }

    [Test]
    public async Task AFailedData_IsReadAsItsError()
    {
        var failed = Context.Error(new global::app.error.ActionError("The basket is empty", "BasketEmpty", 400));
        var wire = await failed.Written(global::app.View.Out);
        var answer = await _page.Evaluate("""
            const data = plang.read(a0);
            const success = data.success;   // known at the read, before anybody asks for the value
            return {
                said: [success, data.type.name, data.error.key, data.error.status.code, data.error.message].join('|'),
                written: await plang.write(data),
            };
            """, wire);
        await Assert.That(answer.GetProperty("said").GetString()).IsEqualTo("false|error|BasketEmpty|400|The basket is empty");

        var written = answer.GetProperty("written").GetString()!;
        await Assert.That(Wire.Same(wire, written)).IsTrue().Because($"plang wrote {wire}, the page {written}");
    }

    [Test]
    public async Task APropertyAddedToAValue_IsReadBesideIt_AndWrittenBack()
    {
        await Context.Variable.Set("name", new Data("name", "Ingi", context: Context));
        var path = new global::app.type.item.variable.parser.@this("%name.lang%", _app.type.list).Variable.Single();
        await (await path.Set(Context.Ok("is"), Context)).IsSuccess();
        var name = await new global::app.type.item.variable.parser.@this("%name%", _app.type.list).Variable.Single().Start(Context);
        await Assert.That(await name.Written(global::app.View.Out)).Contains("\"property\"");

        var (said, _) = await Read(name, "return await plang.say(data) + '|' + await plang.say(data.property.get('lang'))");
        await Assert.That(said).IsEqualTo("Ingi|is");
    }

    [Test]
    public async Task PropertiesThatArrive_AreSkipped()
    {
        var data = Of("Ingi");
        data.Properties["traceId"] = "abc";
        // only plang's own store writes them: a sender that isn't plang could still say some
        var wire = await data.Written(global::app.View.Store);
        await Assert.That(wire).Contains("\"properties\"");

        var answer = await _page.Evaluate("""
            const data = plang.read(a0);
            return { value: await plang.say(data), written: await plang.write(data) };
            """, wire);
        await Assert.That(answer.GetProperty("value").GetString()).IsEqualTo("Ingi");
        await Assert.That(answer.GetProperty("written").GetString()).DoesNotContain("traceId");
    }

    [Test]
    public async Task ASignatureLayer_ReadsItsData_AndHoldsTheSignature()
    {
        _app.RealSigning();
        var wire = await Of("hello").Sent();
        using var sent = JsonDocument.Parse(wire);
        await Assert.That(sent.RootElement.GetProperty("@schema").GetString()).IsEqualTo("signature");

        var answer = await _page.Evaluate("""
            const data = plang.read(a0);
            return {
                said: [data.type.name, await plang.say(data), data.signature.algorithm, await data.signature.identity.key()].join('|'),
                written: await plang.write(data),
            };
            """, wire);
        await Assert.That(answer.GetProperty("said").GetString())
            .IsEqualTo($"text|hello|{sent.RootElement.GetProperty("type").GetString()}|{sent.RootElement.GetProperty("identity").GetString()}");

        var written = answer.GetProperty("written").GetString()!;
        await Assert.That(Wire.Same(wire, written)).IsTrue().Because($"plang wrote {wire}, the page {written}");
    }

    // a value somebody signed is sent under the sender's signature: one over the other, each over one value
    [Test]
    public async Task ASignatureOverAnother_ReadsTheDataUnderBoth_AndIsWrittenAsItCame()
    {
        _app.RealSigning();
        var signed = await (await _app.actor.list.System.Identity(Context))
            .Use(identity => identity.Sign(Of("hello"), null, null, null, Context));
        await signed.IsSuccess();
        var wire = await signed.Sent();
        using var sent = JsonDocument.Parse(wire);
        var under = sent.RootElement.GetProperty("value");
        await Assert.That(under.GetProperty("@schema").GetString()).IsEqualTo("signature");

        var answer = await _page.Evaluate("""
            const data = plang.read(a0);
            if (!data.success) return { said: data.error.message, written: '{}' };
            return {
                said: [data.type.name, await plang.say(data)].join('|'),
                written: await plang.write(data),
            };
            """, wire);
        await Assert.That(answer.GetProperty("said").GetString()).IsEqualTo("text|hello");
        var written = answer.GetProperty("written").GetString()!;
        await Assert.That(Wire.Same(wire, written)).IsTrue().Because($"plang wrote {wire}, the page {written}");
    }

    // a second value could put a signature over what it isn't over
    [Test]
    public async Task ASignatureOverTwoValues_IsRefused()
    {
        _app.RealSigning();
        var wire = await Of("hello").Sent();
        var two = wire[..^1] + ""","value":{"@schema":"data","type":{"name":"text"},"value":"other"}}""";
        await Assert.That(await _page.Text("return plang.read(a0).error?.key ?? 'read'", two)).IsEqualTo("SignatureInvalid");
    }

    // a signature covers the bytes as sent, so the record under it goes out again as it came in
    [Test]
    public async Task ASignedRecord_KeepsItsBytes()
    {
        _app.RealSigning();
        var wire = await Of("þ + < > & '").Sent();
        var written = await _page.Text("return await plang.write(plang.read(a0))", wire);

        using var sent = JsonDocument.Parse(wire);
        using var back = JsonDocument.Parse(written);
        await Assert.That(back.RootElement.GetProperty("value").GetRawText())
            .IsEqualTo(sent.RootElement.GetProperty("value").GetRawText());
    }

    [Test]
    public async Task AnUnsignedData_HoldsNoSignature()
    {
        var holds = await _page.Holds("return plang.read(a0).signature === null", await Of("x").Written(global::app.View.Out));
        await Assert.That(holds).IsTrue();
    }

    // the read takes the record; its value is its type's to read, at the first ask
    [Test]
    public async Task AValue_IsReadByItsType_AtTheFirstAsk()
    {
        var said = await _page.Text("""
            const data = plang.read(a0);
            const before = [data.success, data.type.name].join('|');
            await data.value();
            return before + '|' + data.success;
            """, """{"@schema":"data","type":{"name":"number","kind":"long"},"value":"not a number"}""");
        await Assert.That(said).IsEqualTo("true|number|false");
    }

    [Test]
    [Arguments("9223372036854775807", "long")]
    [Arguments("-9223372036854775808", "long")]
    [Arguments("9007199254740993", "long")]
    [Arguments("123456789012345678901234567890", "biginteger")]
    [Arguments("1234567890.123456789012345678", "decimal")]
    public async Task ALargeNumber_KeepsEveryDigit(string digits, string kind)
    {
        Number number = kind switch
        {
            "long" => long.Parse(digits),
            "biginteger" => BigInteger.Parse(digits),
            _ => decimal.Parse(digits, System.Globalization.CultureInfo.InvariantCulture),
        };
        var said = await _page.Text("""
            const data = plang.read(a0);
            return data.type.kind.name + '|' + await plang.say(data);
            """, await Of(number).Written(global::app.View.Out));
        await Assert.That(said).IsEqualTo($"{kind}|{digits}");
    }

    [Test]
    public async Task EveryData_HasAContext_AndTheContextHasTheApp()
    {
        var holds = await _page.Holds("""
            const data = plang.read(a0);
            const inner = (await data.value()).get('list');
            const entry = (await inner.value()).at(0);
            return [data, inner, entry, plang.app.actor.user.context.ok('x')].every(d => d.context.app === plang.app)
                && plang.app.actor.user.context.app === plang.app
                && plang.app.actor.service.context.app === plang.app;
            """, await Of(new Dictionary<string, object?> { ["list"] = new List<object?> { 1L } }).Written(global::app.View.Out));
        await Assert.That(holds).IsTrue();
    }

    // a null property is a record that says only its value: read as a dict's entry it would be a dict of one
    [Test]
    public async Task ANullProperty_IsANull_BothWays()
    {
        await Context.Variable.Set("name", new Data("name", "Ingi", context: Context));
        var path = new global::app.type.item.variable.parser.@this("%name.note%", _app.type.list).Variable.Single();
        await (await path.Set(Context.Ok(null), Context)).IsSuccess();
        var name = await new global::app.type.item.variable.parser.@this("%name%", _app.type.list).Variable.Single().Start(Context);

        var (said, written) = await Read(name, "return data.property.get('note').type.name");

        await Assert.That(said).IsEqualTo("null");
        await Assert.That(written).Contains("\"note\":{\"value\":null}");
    }

    [Test]
    public async Task ABareNullProperty_IsNotThere()
    {
        var holds = await _page.Holds("return plang.read(a0).property.get('gone') === null",
            """{"@schema":"data","type":{"name":"text"},"value":"x","property":{"gone":null}}""");
        await Assert.That(holds).IsTrue();
    }

    [Test]
    public async Task AnError_KeepsItsCauses_ItsHelp_AndItsStatusInWords()
    {
        var error = new global::app.error.ActionError("The order failed", "OrderFailed", new global::app.type.item.status.@this(507, "out of room"))
        {
            FixSuggestion = "empty the bin",
            HelpfulLinks = "https://plang.is/bin",
            list = { new global::app.error.ActionError("The disk is full", "DiskFull", 400) },
        };
        var wire = await Context.Error(error).Written(global::app.View.Out);
        var answer = await _page.Evaluate("""
            const data = plang.read(a0);
            const { status, fixSuggestion, helpfulLinks, list } = data.error;
            return {
                said: [status.code, status.text, fixSuggestion, helpfulLinks, list.length, list[0].key, list[0].message].join('|'),
                written: await plang.write(data),
            };
            """, wire);
        await Assert.That(answer.GetProperty("said").GetString())
            .IsEqualTo("507|out of room|empty the bin|https://plang.is/bin|1|DiskFull|The disk is full");

        var written = answer.GetProperty("written").GetString()!;
        await Assert.That(Wire.Same(wire, written)).IsTrue().Because($"plang wrote {wire}, the page {written}");
    }

    [Test]
    public async Task AKindWithAKind_IsWrittenWhole()
    {
        const string wire = """{"@schema":"data","type":{"name":"list","kind":{"name":"list","kind":"text"}},"value":[]}""";
        var said = await _page.Text("""
            const data = plang.read(a0);
            return data.type.kind.name + '|' + data.type.kind.kind.name + '|' + await plang.write(data);
            """, wire);
        await Assert.That(said).IsEqualTo("list|text|" + wire);
    }

    // as plang's own IsTruthy
    [Test]
    public async Task AValuesTruth_IsAsPlangSays()
    {
        object?[] values = [null, false, true, "", "false", 0L, 0.0m, 5L, new List<object?>(), new List<object?> { 1L },
            new Dictionary<string, object?>(), new Dictionary<string, object?> { ["a"] = 1L }];
        foreach (var value in values)
        {
            var data = Of(value);
            var expected = (await data.Value())!.IsTruthy();
            var said = await _page.Text("return String((await plang.read(a0).value()).isTruthy)", await data.Written(global::app.View.Out));
            await Assert.That(said).IsEqualTo(expected ? "true" : "false").Because($"{value?.GetType().Name} {value}");
        }
    }

    // inside a list and a dict a record may stand in its signature's layer, as a property may
    [Test]
    public async Task ASignedEntry_IsItsValue_HoldingItsSignature()
    {
        await using var site = new Site();
        await using var page = await Page.Open();
        var signed = await site.Text("inside");

        var said = await page.Text("""
            const list = await plang.read(`{"@schema":"data","type":{"name":"list"},"value":[${a0},"bare"]}`).value();
            const dict = await plang.read(`{"@schema":"data","type":{"name":"dict"},"value":{"one":${a0}}}`).value();
            const said = [];
            for (const data of [list.at(0), list.at(1), dict.get('one')])
                said.push(`${data.name}:${data.type.name}:${await plang.say(data)}:${data.signature !== null}`);
            return said.join();
            """, signed);

        await Assert.That(said).IsEqualTo(":text:inside:true,:text:bare:false,one:text:inside:true");
    }
}
