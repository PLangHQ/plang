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
        // an action that fails before the submit stops it: the form is not sent
        await Assert.That(site.Requests.Count(r => r.Path == "/order")).IsEqualTo(when == "after" ? 1 : 0);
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

    private const string Order = """
        <form id="f" action="/order" method="post" plang-target="#ready"><input id="name" name="name"><button id="send"><span id="icon">send</span></button></form>
        """;

    // a click on a submit button is one ask with two moments: the submit takes no error of its own click away, and the next one does
    [Test]
    [Arguments("mouse", "#f")]
    [Arguments("enter", "#f")]
    [Arguments("script", "#f")]
    [Arguments("mouse", "body")]
    public async Task AnErrorOfTheClickThatSubmits_StaysUntilTheNextSubmit(string how, string element)
    {
        await using var site = new Site().Page("/", Body + Order);
        site.Answer("/order", await site.Text("ordered"));
        await using var page = await Page.Open(site);
        site.Answer("/bind", await site.EventAfter(element, "click", await site.Element("explode", "#log")), await site.Text("bound"));
        await page.Click("#bind");
        await WaitBound(page);

        if (how == "mouse") await page.Press("#icon");   // what the button holds, as a person hits it
        else if (how == "enter") await page.Enter("#name");
        else await page.Click("#send");

        const string ready = "return document.querySelector('#ready').textContent";
        await Assert.That(await page.Until(ready, "ordered")).IsEqualTo("ordered");
        await Assert.That(await page.Text(Errors)).Contains("explode");

        await page.Evaluate("document.querySelector('#f').requestSubmit()");
        await Assert.That(await page.Until(Errors, "")).IsEqualTo("");
    }

    // what the page's own code asks in the click is part of it too: neither the click nor its submit takes that error away
    [Test]
    [Arguments("send")]
    [Arguments("buy")]
    public async Task AnErrorOfThePagesOwnCode_InTheClick_Stays(string id)
    {
        await using var site = new Site().Page("/", Body + Order);
        site.Answer("/order", await site.Text("ordered"));
        await using var page = await Bound(site, "#buy", await Append(site, "a"));
        await WaitBound(page);
        await page.Evaluate("""
            app.goal['/own'].on.call.before(() => { throw 'own'; });
            document.querySelector('#' + a0).addEventListener('click', () => void app.goal['/own'].call());
            """, id);

        await page.Press("#" + id);

        await Assert.That(await page.Until("return document.querySelector('#ready').textContent + document.querySelector('#log').textContent",
            id == "send" ? "ordered" : "bounda")).IsEqualTo(id == "send" ? "ordered" : "bounda");
        await Assert.That(await page.Text(Errors)).IsEqualTo("own");
    }

    // a click submits once: a later submit that names the same button is another ask
    [Test]
    public async Task AnErrorOfASubmit_GoesAtTheNext_ThatNamesTheSameButton()
    {
        await using var site = new Site().Page("/", Body + Order);
        site.Answer("/order", await site.Error("refused"));
        var ordered = await site.Text("ordered");
        await using var page = await Page.Open(site);
        await page.Press("#send");
        await Assert.That(await page.Until(Errors, "refused")).IsEqualTo("refused");

        site.Answer("/order", ordered);
        await page.Evaluate("document.querySelector('#f').requestSubmit(document.querySelector('#send'))");

        await Assert.That(await page.Until("return document.querySelector('#ready').textContent", "ordered")).IsEqualTo("ordered");
        await Assert.That(await page.Text(Errors)).IsEqualTo("");
    }

    // what holds the whole page has no place beside it: its error stands on the page, and goes with it
    [Test]
    [Arguments("body")]
    [Arguments("html")]
    public async Task AnErrorOfThePagesOwnElements_StandsOnThePage_AndGoesWithIt(string element)
    {
        await using var site = new Site().Page("/", Body);
        site.Answer("/other", await site.Html("<p id=other>other</p>"));
        await using var page = await Page.Open(site);
        site.Answer("/bind", await site.Event(element, "click", await site.Element("explode", "#log")), await site.Text("bound"));
        await page.Click("#bind");
        await WaitBound(page);

        const string count = "return String(document.querySelectorAll('body > .plang-error').length)";
        await page.Click("#log");
        await Assert.That(await page.Until(count, "1")).IsEqualTo("1");
        await page.Click("#log");
        await Task.Delay(200);
        await Assert.That(await page.Text(count)).IsEqualTo("1");

        await page.Evaluate("await app.goal['/other'].call()");

        await Assert.That(await page.Until("return document.querySelector('#other')?.textContent ?? ''", "other")).IsEqualTo("other");
        await Assert.That(await page.Text(Errors)).IsEqualTo("");
    }

    [Test]
    public async Task AnEvent_NeitherBeforeNorAfter_IsAnError_NamingIt()
    {
        await using var site = new Site().Page("/", Body);
        var during = (await site.Event("#buy", "click", await Append(site, "a"))).Replace("\"before\"", "\"during\"");
        await Assert.That(during).Contains("during");
        site.Answer("/bind", during);
        await using var page = await Page.Open(site);

        await page.Click("#bind");

        await Assert.That(await page.Until(Errors + ".includes('during').toString()", "true")).IsEqualTo("true");
    }

    private static string Paths(Site site) => string.Join(",", site.Requests.Select(r => r.Path));

    // the same binding again is the one that is there; one with another action is another
    [Test]
    public async Task AnEvent_SentAgain_IsBoundOnce()
    {
        await using var site = new Site().Page("/", Body);
        await using var page = await Bound(site, "#buy", await Append(site, "a"));
        await WaitBound(page);
        var again = await site.Event("#buy", "click", await Append(site, "a"));
        site.Answer("/bind", again, again, await site.Event("#buy", "click", await Append(site, "b")), await site.Text("again"));
        await page.Click("#bind");
        await Assert.That(await page.Until("return document.querySelector('#ready').textContent", "again")).IsEqualTo("again");

        await page.Click("#buy");

        await Assert.That(await page.Until(Log, "ab")).IsEqualTo("ab");
        await Task.Delay(300);
        await Assert.That(await page.Text(Log)).IsEqualTo("ab");
    }

    // what the event calls answers with the event itself, before the moment or after it
    [Test]
    [Arguments("before")]
    [Arguments("after")]
    public async Task AnEvent_ItsOwnCallSendsAgain_RunsOnceAClick(string when)
    {
        await using var site = new Site().Page("/", Body);
        var add = await site.Goal("/cart/add");
        var bind = when == "before" ? await site.Event("#buy", "click", add) : await site.EventAfter("#buy", "click", add);
        site.Answer("/bind", bind, await site.Text("bound"));
        site.Answer("/cart/add", bind);
        await using var page = await Page.Open(site);
        await page.Click("#bind");
        await WaitBound(page);

        foreach (var count in new[] { 2, 3, 4 })
        {
            await page.Click("#buy");
            await site.Request(count);
            await Task.Delay(300);
        }

        await Assert.That(Paths(site)).IsEqualTo("/bind,/cart/add,/cart/add,/cart/add");
    }

    // the page's own code says what it binds, and each is kept
    [Test]
    public async Task ThePagesOwn_BoundTwice_RunsTwice()
    {
        await using var site = new Site().Page("/", Body);
        await using var page = await Page.Open(site);

        await page.Evaluate("""
            window.ran = 0;
            const run = () => { ran++; };
            for (const _ of [1, 2]) app.screen.element['#buy'].on.click.before(run);
            document.querySelector('#buy').click();
            """);

        await Assert.That(await page.Until("return String(ran)", "2")).IsEqualTo("2");
    }

    // body and html outlive every page, and what a page bound on them does not
    [Test]
    [Arguments("body")]
    [Arguments("html")]
    public async Task AnEventOfThePageItself_GoesWithThePageThatBroughtIt(string element)
    {
        await using var site = new Site().Page("/", Body);
        site.Answer("/other", await site.Html("<p id=other>other</p>"));
        await using var page = await Page.Open(site);
        site.Answer("/bind", await site.Event(element, "click", await site.Goal("/seen")), await site.Text("bound"));
        site.Answer("/seen", await Append(site, "s"));
        await page.Click("#bind");
        await WaitBound(page);
        await page.Click("#log");
        await Assert.That(await page.Until(Log, "s")).IsEqualTo("s");

        await page.Evaluate("await app.goal['/other'].call()");
        await Assert.That(await page.Until("return document.querySelector('#other')?.textContent ?? ''", "other")).IsEqualTo("other");
        await page.Click("#other");
        await Task.Delay(300);

        await Assert.That(Paths(site)).IsEqualTo("/bind,/seen,/other");
    }

    // it may say what it binds before it brings its page, and the page before may have had the same
    [Test]
    public async Task AnEventAPageBrings_BeforeItsOwnContent_StaysWithIt()
    {
        await using var site = new Site().Page("/", Body + """<a id="go" href="/other">go</a>""");
        var bind = await site.Event("body", "click", await site.Goal("/seen"));
        site.Answer("/bind", bind, await site.Text("bound"));
        site.Answer("/other", bind, await site.Html("<p id=other>other</p>"));
        site.Answer("/seen", await site.Element("append", "body", await site.Text("")));
        await using var page = await Page.Open(site);
        await page.Click("#bind");
        await WaitBound(page);

        await page.Evaluate("await app.goal['/other'].call()");
        await page.Click("#other");
        await site.Request(3);
        await Task.Delay(300);

        await Assert.That(Paths(site)).IsEqualTo("/bind,/other,/seen");
    }

    // the click was on the page that bound it, though the page is another when it is done
    [Test]
    public async Task AnEventAfterAClick_RunsWhenTheClickBringsAnotherPage_AndNotAgainThere()
    {
        await using var site = new Site().Page("/", Body + """<a id="go" href="/other">go</a>""");
        site.Answer("/bind", await site.EventAfter("body", "click", await site.Goal("/seen")), await site.Text("bound"));
        site.Answer("/other", await site.Html("<p id=other>other</p>"));
        site.Answer("/seen", await site.Element("append", "body", await site.Text("")));
        await using var page = await Page.Open(site);
        await page.Evaluate("await app.goal['/bind'].call()");
        await page.Evaluate("""document.body.insertAdjacentHTML('beforeend', '<a id="go" href="/other">go</a>')""");

        await page.Click("#go");
        await site.Request(3);
        await page.Click("#other");
        await Task.Delay(300);

        await Assert.That(Paths(site)).IsEqualTo("/bind,/other,/seen");
    }

    // the server signs the call inside: it is that call, and the same one signed again is no other binding
    [Test]
    public async Task ASignedAction_Runs_AndSignedAgainIsBoundOnce()
    {
        await using var site = new Site().Page("/", Body);
        var add = await site.Goal("/cart/add", "id", await site.Text("five"));
        string first = await site.Event("#buy", "click", await site.Signed(add)), again = await site.Event("#buy", "click", await site.Signed(add));
        await Assert.That(again).IsNotEqualTo(first);
        site.Answer("/bind", first, again, await site.Text("bound"));
        site.Answer("/cart/add", await Append(site, "a"));
        await using var page = await Page.Open(site);
        await page.Click("#bind");
        await WaitBound(page);

        await page.Click("#buy");

        await Assert.That(await page.Until(Log, "a")).IsEqualTo("a");
        await Task.Delay(300);
        await Assert.That(Paths(site)).IsEqualTo("/bind,/cart/add");
        await Assert.That((await site.Request(2)).Entry("id")).IsEqualTo("text|five");
    }
}
