using System.Text.Json;

namespace PLang.Tests.Js;

/// <summary>A page's forms, links and goals send signed Data; the links and clicks that are the browser's stay its.
/// </summary>
[ParallelLimiter<Browsers>]
public class SendTests
{
    private const string Out = """<div id="out"></div>""";

    [Test]
    public async Task AForm_SendsItsInputs_AsTypedData_Signed_InTheBody()
    {
        await using var site = new Site().Page("/", """
            <form id="f" action="/order/create" method="post" plang-target="#out">
              <input name="name" value="Jón"><input type="number" name="qty" value="3">
              <input type="checkbox" name="gift" checked><button>Order</button>
            </form>
            """ + Out);
        site.Answer("/order/create", await site.Text("ordered"));
        await using var page = await Page.Open(site);

        await page.Click("#f button");
        var request = await site.Request();

        await Assert.That(request.Method + " " + request.Path).IsEqualTo("POST /order/create");
        await Assert.That(request["content-type"]).StartsWith("application/plang");
        await Assert.That(request["accept"]).Contains("application/plang");
        await Assert.That(request["x-signature"]).IsNull();
        await Assert.That(request.Signed.GetProperty("@schema").GetString()).IsEqualTo("signature");
        await Assert.That(request.Signed.GetProperty("signature").GetString()).IsNotEmpty();
        await Assert.That(request.Signed.GetProperty("value").GetProperty("type").GetProperty("name").GetString()).IsEqualTo("dict");
        await Assert.That(request.Entry("name")).IsEqualTo("text|Jón");
        await Assert.That(request.Entry("qty")).IsEqualTo("number|3");
        await Assert.That(request.Entry("gift")).IsEqualTo("bool|true");
        await Assert.That(await page.Until("return document.querySelector('#out').textContent", "ordered")).IsEqualTo("ordered");
    }

    [Test]
    [Arguments("""<a id="go" href="/search?q=chairs" plang-target="#out">go</a>""")]
    [Arguments("""<form action="/search" plang-target="#out"><input name="q" value="chairs"><button id="go">go</button></form>""")]
    public async Task ALink_AndAGetForm_SendTheSignatureInTheHeader_AndLoadNoPage(string html)
    {
        await using var site = new Site().Page("/", html + Out);
        site.Answer("/search", await site.Text("found"));
        await using var page = await Page.Open(site);
        await page.Evaluate("window.marker = 'same page'");

        await page.Click("#go");
        var request = await site.Request();

        await Assert.That(request.Method + " " + request.PathAndQuery).IsEqualTo("GET /search?q=chairs");
        await Assert.That(request.Body).IsEmpty();
        await Assert.That(request["accept"]).Contains("application/plang");
        await Assert.That(request["x-signature"]).IsNotNull();
        await Assert.That(request.Signed.GetProperty("@schema").GetString()).IsEqualTo("signature");
        // it holds nothing
        var record = request.Signed.GetProperty("value");
        await Assert.That(!record.TryGetProperty("value", out var held) || held.ValueKind == JsonValueKind.Null).IsTrue();
        await Assert.That(await page.Until("return document.querySelector('#out').textContent", "found")).IsEqualTo("found");
        await Assert.That(await page.Text("return String(window.marker)")).IsEqualTo("same page");
    }

    [Test]
    public async Task TheSignaturesContract_SaysTheMethod_AndTheWholeAddress()
    {
        await using var site = new Site().Page("/", """
            <a id="a" href="/product?page=2" plang-target="#out">next</a>
            <form action="/order/create" method="post" plang-target="#out"><button id="b">go</button></form>
            """ + Out);
        site.Answer("/product", await site.Text("page two"));
        site.Answer("/order/create", await site.Text("ordered"));
        await using var page = await Page.Open(site);

        await page.Click("#a");
        var link = await site.Request(1);
        await page.Click("#b");
        var form = await site.Request(2);

        await Assert.That(link.Contract).IsEqualTo($"plang request GET {page.At("/product?page=2")}");
        await Assert.That(form.Contract).IsEqualTo($"plang request POST {page.At("/order/create")}");
    }

    // a signature is kept with the record it signed, so a send that reused one would send what was, to where it was
    [Test]
    public async Task EachSend_SignsACopy_OfTheDataAsItIs()
    {
        await using var site = new Site().Page("/", Out);
        site.Answer("/order/create");
        site.Answer("/order/save");
        await using var page = await Page.Open(site);

        var kept = await page.Text("""
            const user = app.actor.user;
            const data = user.context.ok({ id: 5 });
            await app.goal['/order/create'].call(data);
            await app.goal['/order/create'].call(data);
            const signed = await user.identity.sign(user.context.ok({ id: 6 }));
            const before = signed.signature;
            await app.goal['/order/save'].call(signed);
            return (data.signature === null) + '|' + (signed.signature === before);
            """);
        var first = await site.Request(1);
        var second = await site.Request(2);
        var third = await site.Request(3);

        await Assert.That(kept).IsEqualTo("true|true");
        await Assert.That(second.Signed.GetProperty("nonce").GetString())
            .IsNotEqualTo(first.Signed.GetProperty("nonce").GetString());
        await Assert.That(third.Contract).IsEqualTo(third.Expected);
        await Assert.That(third.Entry("id")).IsEqualTo("number|6");
    }

    // a plain link is taken (the control); each of the others is left for the browser
    [Test]
    public async Task WhatIsTheBrowsers_StaysTheBrowsers()
    {
        await using var site = new Site().Page("/", """
            <a id="plain" href="/a">plain</a>
            <a id="external" rel="external" href="/terms.pdf">terms</a>
            <a id="blank" target="_blank" href="/a">blank</a>
            <a id="download" download href="/a">download</a>
            <a id="section" href="#reviews">reviews</a>
            <a id="top" href="#">a script's button</a>
            <a id="elsewhere" href="http://example.invalid/x">elsewhere</a>
            <a id="made">a file the page's own code made</a>
            """);
        site.Answer("/a");
        await using var page = await Page.Open(site);

        var taken = await page.Text("""
            document.querySelector('#made').href = URL.createObjectURL(new Blob(['a report']));
            // after plang.js's own listeners: what it took is prevented already; nothing else is let go anywhere
            let taken;
            for (const type of ['click', 'auxclick'])
                window.addEventListener(type, e => { taken = e.defaultPrevented; e.preventDefault(); });
            const tried = [
                ['plain', '#plain'], ['external', '#external'], ['blank', '#blank'], ['download', '#download'],
                ['section', '#section'], ['top', '#top'], ['elsewhere', '#elsewhere'], ['made', '#made'],
                ['ctrl', '#plain', { ctrlKey: true }], ['meta', '#plain', { metaKey: true }],
                ['shift', '#plain', { shiftKey: true }], ['middle', '#plain', { button: 1 }, 'auxclick'],
            ];
            const answers = [];
            for (const [name, selector, init = {}, type = 'click'] of tried) {
                taken = false;
                document.querySelector(selector).dispatchEvent(
                    new MouseEvent(type, { bubbles: true, cancelable: true, button: 0, ...init }));
                if (taken) answers.push(name);
            }
            return answers.join();
            """);

        await Assert.That(taken).IsEqualTo("plain");
    }

    [Test]
    public async Task ABeforeSubmit_AnsweringFalse_SendsNothing()
    {
        await using var site = new Site().Page("/", """
            <form id="a" action="/a" method="post"><input name="x" value="1"></form>
            <form id="b" action="/b" method="post"><input name="x" value="2"></form>
            """);
        site.Answer("/a");
        site.Answer("/b");
        await using var page = await Page.Open(site);

        await page.Evaluate("""
            app.screen.element['#a'].on.submit.before(() => false);
            document.querySelector('#a').requestSubmit();
            await new Promise(done => setTimeout(done, 300));
            document.querySelector('#b').requestSubmit();
            """);
        await site.Request();
        await Task.Delay(300);

        await Assert.That(string.Join(",", site.Requests.Select(r => r.Path))).IsEqualTo("/b");
    }

    // one name on several is a list, whatever number is chosen; an input named as a form's own member hides nothing
    [Test]
    public async Task AFormsInputs_AreEachWhatTheyAre()
    {
        await using var site = new Site().Page("/", """
            <form id="f" action="/save" method="post" plang-target="#out">
              <input name="action" value="ship"><input type="hidden" name="filled">
              <input type="number" name="id" value="9007199254740993"><input type="number" name="none">
              <input type="checkbox" name="news">
              <input type="checkbox" name="size" value="s" checked><input type="checkbox" name="size" value="m">
              <input type="radio" name="color" value="red"><input type="radio" name="color" value="blue" checked>
              <select name="land"><option>is</option><option selected>no</option></select>
              <input name="off" value="x" disabled><input name="__proto__" value="kept">
              <button name="way" value="slow">a</button><button id="b" name="way" value="fast">b</button>
            </form>
            """ + Out);
        site.Answer("/save", await site.Text("saved"));
        await using var page = await Page.Open(site);

        await page.Evaluate("app.screen.element['#f'].on.submit.before(() => { document.querySelector('[name=filled]').value = 'before'; })");
        await page.Click("#b");
        var request = await site.Request();

        await Assert.That(request.Path).IsEqualTo("/save");
        foreach (var (name, expected) in new[]
                 {
                     ("action", "text|ship"), ("filled", "text|before"), ("id", "number|9007199254740993"), ("news", "bool|false"),
                     ("color", "text|blue"), ("land", "text|no"), ("way", "text|fast"), ("__proto__", "text|kept"),
                 })
            await Assert.That(request.Entry(name)).IsEqualTo(expected);
        var held = request.Signed.GetProperty("value").GetProperty("value");
        await Assert.That(held.GetProperty("size").GetProperty("value").GetArrayLength()).IsEqualTo(1);
        await Assert.That(held.GetProperty("none").ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(held.TryGetProperty("off", out _)).IsFalse();
    }

    [Test]
    public async Task ABeforeThatThrows_SendsNothing_AndIsShown()
    {
        await using var site = new Site().Page("/", """<form id="a" action="/a" method="post"></form>""");
        site.Answer("/a");
        await using var page = await Page.Open(site);

        await page.Evaluate("""
            app.goal['/a'].on.call.before(() => { throw new Error('not today'); });
            document.querySelector('#a').requestSubmit();
            """);

        const string shown = """
            return String(document.querySelector('#a').nextElementSibling?.textContent.includes('not today'))
                + document.querySelectorAll('.plang-error').length;
            """;
        await Assert.That(await page.Until(shown, "true1")).IsEqualTo("true1");
        // asked again, it says it once
        await page.Evaluate("document.querySelector('#a').requestSubmit(); await new Promise(done => setTimeout(done, 200))");
        await Assert.That(await page.Text(shown)).IsEqualTo("true1");
        await Assert.That(site.Requests.Count).IsEqualTo(0);
    }

    // the plain one is taken (the control), and one whose button names a way of its own goes that way
    [Test]
    public async Task AFormThatIsTheBrowsers_StaysTheBrowsers()
    {
        await using var site = new Site().Page("/", """
            <form id="plain" action="/a" method="post"></form>
            <form id="elsewhere" action="http://example.invalid/x" method="post"></form>
            <form id="external" rel="external" action="/a" method="post"></form>
            <form id="blank" target="_blank" action="/a" method="post"></form>
            <form id="dialog" method="dialog"></form>
            <form id="file" action="/a" method="post"><input type="file" name="doc"></form>
            <form id="tied" action="/a" method="post"></form><input type="file" name="doc" form="tied">
            <form id="button" action="/wrong"><button id="b" formaction="/b" formmethod="post">b</button></form>
            """);
        site.Answer("/a");
        site.Answer("/b");
        await using var page = await Page.Open(site);

        var taken = await page.Text("""
            let taken;
            window.addEventListener('submit', e => { taken = e.defaultPrevented; e.preventDefault(); });
            const answers = [];
            for (const form of document.querySelectorAll('form:not(#button)')) {
                taken = false;
                form.requestSubmit();
                if (taken) answers.push(form.id);
            }
            return answers.join();
            """);
        await site.Request(1);
        await page.Click("#b");
        var button = await site.Request(2);

        await Assert.That(taken).IsEqualTo("plain");
        await Assert.That(button.Method + " " + button.Path).IsEqualTo("POST /b");
    }

    [Test]
    public async Task ASelectorThatIsNone_IsRefusedWhereItIsWritten_AndStopsNoForm()
    {
        await using var site = new Site().Page("/", """<form id="b" action="/b" method="post"></form>""");
        site.Answer("/b");
        await using var page = await Page.Open(site);

        var refused = await page.Text("""
            try { app.screen.element['#a['].on.submit.before(() => false); return 'taken'; }
            catch (thrown) { return thrown.error.key; }
            """);
        await page.Evaluate("document.querySelector('#b').requestSubmit()");
        var request = await site.Request();

        await Assert.That(refused).IsEqualTo("SelectorInvalid");
        await Assert.That(request.Path).IsEqualTo("/b");
    }

    // the browser answers `form.matches` with the input of that name
    [Test]
    [Arguments("q")]
    [Arguments("matches")]
    [Arguments("getAttribute")]
    [Arguments("elements")]
    [Arguments("after")]
    [Arguments("isConnected")]
    public async Task AnInputsName_StandsInNoOnesWay(string name)
    {
        await using var site = new Site().Page("/", $"""<form id="f" action="/buy" method="post" plang-target="#out"><input name="{name}" value="kept"></form>""" + Out);
        site.Answer("/buy", await site.Error("out of stock"));
        await using var page = await Page.Open(site);

        await page.Evaluate("""
            app.screen.element['#f'].on.submit.before(() => { window.ran = 1; });
            document.querySelector('#f').requestSubmit();
            """);

        const string shown = "return document.querySelector('.plang-error')?.previousElementSibling?.outerHTML.slice(0, 5) + '|' + window.ran";
        await Assert.That(await page.Until(shown, "<form|1")).IsEqualTo("<form|1");
        await Assert.That((await site.Request()).Entry(name)).IsEqualTo("text|kept");
    }

    // a confirm said no to on a delete link, say: what the page's own code prevents is not sent
    [Test]
    public async Task WhatThePagePrevents_IsNotSent()
    {
        await using var site = new Site().Page("/", """
            <a id="no" href="/no">no</a><form id="never" action="/never" method="post"></form>
            <a href="/yes"><span id="yes">yes</span></a>
            """);
        site.Answer("/yes");
        await using var page = await Page.Open(site);

        await page.Evaluate("""
            for (const [selector, type] of [['#no', 'click'], ['#never', 'submit']])
                document.querySelector(selector).addEventListener(type, event => event.preventDefault());
            document.querySelector('#no').click();
            document.querySelector('#never').requestSubmit();
            document.querySelector('#yes').click();
            """);
        await site.Request();
        await Task.Delay(300);

        await Assert.That(string.Join(",", site.Requests.Select(r => r.Path))).IsEqualTo("/yes");
    }
}
