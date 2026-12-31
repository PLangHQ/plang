namespace PLang.Tests.Js;

/// <summary>An <c>event</c> the server sends: its actions, run in order on the moment, for as long as its element is.
/// </summary>
[ParallelLimiter<Browsers>]
public class EventTests
{
    // /bind binds what a test says, then writes 'bound'
    private const string Body = """
        <a id="bind" href="/bind" plang-target="#ready">bind</a><p id="ready"></p>
        <div id="box"><button id="buy" type="button">buy</button></div><p id="log"></p>
        """;

    private const string Log = "return document.querySelector('#log').textContent";

    private const string Errors = "return [...document.querySelectorAll('.plang-error')].map(e => e.textContent).join()";

    private static async Task<string> Append(Site site, string characters)
        => await site.Element("append", "#log", await site.Text(characters));

    private static async Task<Page> Bound(Site site, string element, params string[] action)
    {
        site.Answer("/bind", await site.Event(element, "click", action), await site.Text("bound"));
        var page = await Page.Open(site);
        await page.Click("#bind");
        return page;
    }

    private static async Task WaitBound(Page page)
        => await Assert.That(await page.Until("return document.querySelector('#ready').textContent", "bound")).IsEqualTo("bound");

    // the goal between the two writes: each action is done before the next starts
    [Test]
    public async Task AClick_RunsItsActions_InOrder_EachTime()
    {
        await using var site = new Site().Page("/", Body);
        site.Answer("/cart/add", await Append(site, "c"));
        await using var page = await Bound(site, "#buy", await Append(site, "a"),
            await site.Goal("/cart/add", "id", await site.Text("five")), await Append(site, "b"));
        await WaitBound(page);

        await page.Click("#buy");
        await Assert.That(await page.Until(Log, "acb")).IsEqualTo("acb");
        await page.Click("#buy");
        await Assert.That(await page.Until(Log, "acbacb")).IsEqualTo("acbacb");
        await Assert.That((await site.Request(2)).Entry("id")).IsEqualTo("text|five");
    }

    // taken away by the page's own code, and another of the same id put in its place
    [Test]
    public async Task AnEvent_GoesWithItsElement_AndIsNotTheNextOnes()
    {
        await using var site = new Site().Page("/", Body);
        await using var page = await Bound(site, "#buy", await Append(site, "a"));
        await WaitBound(page);
        await page.Click("#buy");
        await Assert.That(await page.Until(Log, "a")).IsEqualTo("a");

        await page.Evaluate("""
            document.querySelector('#box').innerHTML = '';
            await new Promise(done => setTimeout(done, 100));
            document.querySelector('#box').innerHTML = '<button id="buy" type="button">buy</button>';
            document.querySelector('#buy').click();
            """);
        await Task.Delay(300);

        await Assert.That(await page.Text(Log)).IsEqualTo("a");
    }

    [Test]
    public async Task AnEvent_OnASelectorThatMatchesNothing_IsAnError()
    {
        await using var site = new Site().Page("/", Body);
        await using var page = await Bound(site, "#nowhere", await Append(site, "a"));
        await WaitBound(page);

        await Assert.That(await page.Until(
            "return String([...document.querySelectorAll('.plang-error')].some(e => e.textContent.includes('#nowhere')))", "true"))
            .IsEqualTo("true");
    }

    [Test]
    public async Task AnActionThatFails_StopsTheRest_AndIsShown()
    {
        await using var site = new Site().Page("/", Body);
        await using var page = await Bound(site, "#buy",
            await Append(site, "a"), await site.Element("explode", "#log"), await Append(site, "b"));
        await WaitBound(page);

        await page.Click("#buy");

        await Assert.That(await page.Until(
            "return String([...document.querySelectorAll('.plang-error')].some(e => e.textContent.includes('explode')))", "true"))
            .IsEqualTo("true");
        await Task.Delay(300);
        await Assert.That(await page.Text(Log)).IsEqualTo("a");
    }

    [Test]
    public async Task ASubmit_RunsItsActions_BeforeTheFormIsSent()
    {
        await using var site = new Site().Page("/", Body + """<form id="f" action="/order" method="post" plang-target="#ready"></form>""");
        site.Answer("/order", await site.Text("ordered"));
        site.Answer("/bind", await site.Event("#f", "submit", await Append(site, "a")), await site.Text("bound"));
        await using var page = await Page.Open(site);
        await page.Click("#bind");
        await WaitBound(page);

        await page.Evaluate("document.querySelector('#f').requestSubmit()");

        const string shown = "return document.querySelector('#log').textContent + '|' + document.querySelector('#ready').textContent";
        await Assert.That(await page.Until(shown, "a|ordered")).IsEqualTo("a|ordered");
    }

    [Test]
    public async Task AnEvent_OnAMomentThereIsNoneOf_IsAnError_NamingIt()
    {
        await using var site = new Site().Page("/", Body);
        site.Answer("/bind", await site.Event("#buy", "sneeze", await Append(site, "a")));
        await using var page = await Page.Open(site);

        await page.Click("#bind");

        await Assert.That(await page.Until(Errors + ".includes('sneeze').toString()", "true")).IsEqualTo("true");
    }

    // one submit is one ask: what its events run after it takes no error of it away
    [Test]
    [Arguments("after", "refused")]
    [Arguments("both", "explode")]
    public async Task AnErrorOfASubmit_StaysWhenItsEventsRunAfter(string when, string expected)
    {
        await using var site = new Site().Page("/", Body + """<form id="f" action="/order" method="post" plang-target="#ready"></form>""");
        site.Answer("/order", await site.Error("refused"));
        var after = await site.EventAfter("#f", "submit", await Append(site, "a"));
        var bound = await site.Text("bound");
        if (when == "after") site.Answer("/bind", after, bound);
        else site.Answer("/bind", await site.Event("#f", "submit", await site.Element("explode", "#log")), after, bound);
        await using var page = await Page.Open(site);
        await page.Click("#bind");
        await WaitBound(page);

        await page.Evaluate("document.querySelector('#f').requestSubmit()");

        await Assert.That(await page.Until(Log, "a")).IsEqualTo("a");
        await Assert.That(await page.Text(Errors)).Contains(expected);
    }

    // the next click on what asks something takes the errors of the one before; a click on anything else takes none
    [Test]
    public async Task AnErrorOfAClick_StaysUntilTheNextClickThere()
    {
        await using var site = new Site().Page("/", Body);
        await using var page = await Bound(site, "#buy", await site.Goal("/cart/add"));
        site.Answer("/cart/add", await site.Error("first"));
        var second = await site.Error("second");
        await WaitBound(page);

        await page.Click("#buy");
        await Assert.That(await page.Until(Errors, "first")).IsEqualTo("first");
        await page.Click("#log");
        await Task.Delay(200);
        await Assert.That(await page.Text(Errors)).IsEqualTo("first");
        site.Answer("/cart/add", second);
        await page.Click("#buy");
        await Assert.That(await page.Until(Errors, "second")).IsEqualTo("second");
    }

    [Test]
    public async Task ASubmit_OfWhatIsNoForm_IsAnError()
    {
        await using var site = new Site().Page("/", Body);
        site.Answer("/bind", await site.Event("#buy", "submit", await Append(site, "a")));
        await using var page = await Page.Open(site);

        await page.Click("#bind");

        await Assert.That(await page.Until(Errors + ".includes('submit').toString()", "true")).IsEqualTo("true");
    }
}
