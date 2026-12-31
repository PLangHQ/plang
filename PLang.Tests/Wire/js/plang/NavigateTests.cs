namespace PLang.Tests.Js;

/// <summary>A <c>navigate</c> the server sends: the browser's history, moved.</summary>
[ParallelLimiter<Browsers>]
public class NavigateTests
{
    private const string Go = """<a id="go" href="/do" plang-target="#none">go</a><p id="out">here</p>""";

    private const string At = "return location.pathname";

    private static async Task<string> Written(Site site, string text)
        => await site.Element("replace", "body", await site.Text(text));

    [Test]
    public async Task ANavigate_ChangesTheAddress_AsksNothing_AndBackAsksAgain()
    {
        await using var site = new Site().Page("/", Go);
        site.Answer("/do", await site.Navigate("/cart?step=2"));
        site.Answer("/", await Written(site, "home again"));
        await using var page = await Page.Open(site);
        var entries = await page.Text("return String(history.length)");

        await page.Click("#go");
        await Assert.That(await page.Until("return location.pathname + location.search", "/cart?step=2")).IsEqualTo("/cart?step=2");
        await Task.Delay(300);
        await Assert.That(site.Requests.Count).IsEqualTo(1);
        await Assert.That(await page.Text("return document.querySelector('#out').textContent")).IsEqualTo("here");
        await Assert.That(await page.Text("return String(history.length)")).IsEqualTo((int.Parse(entries) + 1).ToString());

        await page.Evaluate("history.back()");
        await Assert.That(await page.Until("return document.body.textContent", "home again")).IsEqualTo("home again");
        await Assert.That((await site.Request(2)).Path).IsEqualTo("/");
    }

    [Test]
    public async Task ANavigate_ThatReplaces_AddsNoEntry()
    {
        await using var site = new Site().Page("/", Go);
        site.Answer("/do", await site.Navigate("/cart", replace: true));
        await using var page = await Page.Open(site);
        var entries = await page.Text("return String(history.length)");

        await page.Click("#go");

        await Assert.That(await page.Until(At, "/cart")).IsEqualTo("/cart");
        await Assert.That(await page.Text("return String(history.length)")).IsEqualTo(entries);
    }

    // the history is / then /a then /b
    [Test]
    [Arguments(-1, false, "/a")]
    [Arguments(-2, false, "/")]
    [Arguments(1, true, "/b")]
    public async Task ANavigate_WithAStep_MovesInTheHistory(int step, bool backFirst, string expected)
    {
        await using var site = new Site().Page("/", "");
        site.Answer("/do", await site.Navigate(step: step));
        foreach (var path in new[] { "/", "/a", "/b" }) site.Answer(path, await Written(site, path));
        await using var page = await Page.Open(site);
        await page.Evaluate("history.pushState(null, '', '/a'); history.pushState(null, '', '/b')");
        if (backFirst)
        {
            await page.Evaluate("history.back()");
            await Assert.That(await page.Until(At, "/a")).IsEqualTo("/a");
        }

        await page.Evaluate("await app.goal['/do'].call()");

        await Assert.That(await page.Until(At, expected)).IsEqualTo(expected);
    }

    [Test]
    public async Task ANavigate_WithStepZero_LoadsThePageAnew()
    {
        await using var site = new Site().Page("/", Go);
        site.Answer("/do", await site.Navigate(step: 0));
        await using var page = await Page.Open(site);
        await page.Evaluate("window.marker = 'same page'");

        await page.Click("#go");

        await Assert.That(await page.Until("return String(window.marker) + '|' + !!window.app", "undefined|true"))
            .IsEqualTo("undefined|true");
    }

    [Test]
    [Arguments("http://example.invalid/x")]
    [Arguments("data:text/html,<script>window.taken=1</script>")]
    [Arguments("javascript:window.taken=1")]
    public async Task ANavigate_ToAnotherSiteOrProtocol_IsRefused(string address)
    {
        await using var site = new Site().Page("/", Go);
        site.Answer("/do", await site.Navigate(address));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        // refused as an address, not for being a type plang.js lacks
        const string shown = """
            const error = document.querySelector('.plang-error')?.textContent;
            return String(!!error && !error.includes('there is no type')) + '|' + location.href.endsWith(location.host + '/') + '|' + window.taken;
            """;
        await Assert.That(await page.Until(shown, "true|true|undefined")).IsEqualTo("true|true|undefined");
    }

    // what an answer shows after it moved the page is at that address, not at the goal's
    [Test]
    public async Task WhatAnAnswerShows_AfterItNavigated_IsAtThatAddress()
    {
        await using var site = new Site().Page("/", """<a id="go" href="/do">go</a>""");
        site.Answer("/do", await site.Navigate("/cart"), await site.Text("the cart"));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        await Assert.That(await page.Until("return document.body.textContent + '|' + location.pathname", "the cart|/cart"))
            .IsEqualTo("the cart|/cart");
    }

    // the person has gone on to another page: what is shown there keeps its address
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ANavigate_ThatComesLate_MovesNothing(bool step)
    {
        var rest = new TaskCompletionSource();
        await using var site = new Site().Page("/", """<a id="slow" href="/slow">slow</a><a id="fast" href="/fast">fast</a>""");
        var nothing = await site.Element("append", "body", await site.Text(""));
        var navigate = step ? await site.Navigate(step: -1) : await site.Navigate("/cart");
        site.Answer("/slow", _ => new Reply(nothing, navigate) { Rest = rest.Task });
        site.Answer("/fast", await site.Text("the fast page"));
        await using var page = await Page.Open(site);
        const string shown = "return document.body.textContent + '|' + location.pathname";

        await page.Click("#slow");
        await site.Request();
        await page.Click("#fast");
        await Assert.That(await page.Until(shown, "the fast page|/fast")).IsEqualTo("the fast page|/fast");
        rest.SetResult();
        await Task.Delay(400);

        await Assert.That(await page.Text(shown)).IsEqualTo("the fast page|/fast");
    }

    [Test]
    public async Task ANavigate_WithNoAddressAndNoStep_IsAnError_AndLoadsNothing()
    {
        await using var site = new Site().Page("/", Go);
        site.Answer("/do", await site.Navigate());
        await using var page = await Page.Open(site);
        await page.Evaluate("window.marker = 'same page'");

        await page.Click("#go");

        const string shown = "return window.marker + '|' + !!document.querySelector('.plang-error')?.textContent.includes('navigate')";
        await Assert.That(await page.Until(shown, "same page|true")).IsEqualTo("same page|true");
    }

    // the page is at the new address: one asked for before it doesn't come in its place
    [Test]
    public async Task ANavigate_LetsNoPageAskedForBefore_ComeAfterIt()
    {
        var rest = new TaskCompletionSource();
        await using var site = new Site().Page("/", """<a id="slow" href="/slow">slow</a>""" + Go);
        var nothing = await site.Element("append", "body", await site.Text(""));
        var late = await site.Text("the slow page");
        site.Answer("/slow", _ => new Reply(nothing, late) { Rest = rest.Task });
        site.Answer("/do", await site.Navigate("/cart"));
        await using var page = await Page.Open(site);

        await page.Click("#slow");
        await site.Request();
        await page.Click("#go");
        await Assert.That(await page.Until(At, "/cart")).IsEqualTo("/cart");
        rest.SetResult();
        await Task.Delay(400);

        await Assert.That(await page.Text("return location.pathname + '|' + document.querySelector('#out')?.textContent")).IsEqualTo("/cart|here");
    }
}
