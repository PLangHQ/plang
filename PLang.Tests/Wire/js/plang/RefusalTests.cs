namespace PLang.Tests.Js;

/// <summary>What plang.js can't read is an error Data: never a guess, never an exception reaching the page.</summary>
[ParallelLimiter<Browsers>]
public class RefusalTests : IAsyncDisposable
{
    private Page _page = null!;

    [Before(Test)]
    public async Task Open() => _page = await Page.Open();

    public async ValueTask DisposeAsync()
    {
        if (_page != null) await _page.DisposeAsync();
    }

    // the read, and the first ask of its value: what failed, or "read" when nothing did
    private Task<string> Refusal(string wire) => _page.Text("""
        const data = plang.read(a0);
        await data.value();
        return data.success ? 'read' : data.error.message;
        """, wire);

    [Test]
    public async Task ATypeThereIsNoFolderFor_IsAnErrorNamingIt()
    {
        var said = await Refusal("""{"@schema":"data","type":{"name":"nosuchtype"},"value":"x"}""");
        await Assert.That(said).Contains("nosuchtype");
    }

    [Test]
    public async Task ALayerOfAnUnknownSchema_IsRefused()
    {
        var said = await Refusal("""{"@schema":"nosuchlayer","type":{"name":"text"},"value":"x"}""");
        await Assert.That(said).Contains("nosuchlayer");
    }

    [Test]
    public async Task AValueWithNoType_IsRefused()
    {
        var said = await Refusal("""{"@schema":"data","value":"x"}""");
        await Assert.That(said).IsNotEqualTo("read");
        await Assert.That(said).Contains("type");
    }

    [Test]
    public async Task ANullWithNoType_IsRead()
    {
        await Assert.That(await Refusal("""{"@schema":"data","value":null}""")).IsEqualTo("read");
    }

    // each is one character or one level from what is read
    [Test]
    public async Task NearlyTheFormat_IsAnErrorData()
    {
        var said = await _page.Text("""
            const row = value => `{"@schema":"data","type":{"name":"list"},"value":${value}}`;
            const nested = levels => row('['.repeat(levels) + ']'.repeat(levels));
            const wrong = [];
            for (const wire of [row('[1,]'), row('[,1]'), row('[1 2]'), row('[01]'), row('[1}'), row('[tru]'), row('["\\x"]'),
                row('["a\nb"]'), row('[1]') + 'x', row('[1]').slice(0, -1), row('[1]').replace('",', '"'), nested(64)]) {
                const data = plang.read(wire);
                await data.value();
                if (data.success) wrong.push('read: ' + wire);
            }
            for (const wire of [row('[1]'), ` ${row(' [ 1 , -0.5e+3 ] ')}\n`, row('[]'), nested(63)]) {
                const data = plang.read(wire);
                await data.value();
                if (!data.success) wrong.push('refused: ' + wire + ' ' + data.error.message);
            }
            return wrong.join('\n');
            """);
        await Assert.That(said).IsEqualTo("");
    }

    [Test]
    public async Task AJavaScriptValueNoTypeTakes_IsAnErrorData()
    {
        var said = await _page.Text("""
            const context = plang.app.actor.user.context;
            return [NaN, Infinity, () => 1, Symbol('x'), new Date(), { deep: [new Map()] }]
                .map(value => context.ok(value).error?.key ?? 'made').join();
            """);
        await Assert.That(said).IsEqualTo("NumberNotFinite,NumberNotFinite," + string.Join(",", Enumerable.Repeat("CreateItemDeclined", 4)));
    }

    [Test]
    [Arguments("<html>502 Bad Gateway</html>")]
    [Arguments("{\"@schema\":\"data\",\"type\":{\"name\":\"text\"},\"value\":\"cut sho")]
    [Arguments("")]
    [Arguments("42")]
    [Arguments("null")]
    [Arguments("{\"@schema\":\"data\",\"type\":\"text\",\"value\":\"x\"}")]
    public async Task WhatIsNotTheFormat_IsAnErrorData_NotAnException(string wire)
    {
        // Text() fails the test on a throw in the page, so an answer here is an answer and no exception
        var said = await _page.Text("""
            const data = plang.read(a0);
            await data.value();
            return data.success + '|' + (data.success ? '' : data.error.key);
            """, wire);
        await Assert.That(said).StartsWith("false|");
        await Assert.That(said).IsNotEqualTo("false|");
    }
}
