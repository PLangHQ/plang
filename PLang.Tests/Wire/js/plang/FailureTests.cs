namespace PLang.Tests.Js;

/// <summary>What goes wrong is seen: an element of class <c>plang-error</c>, next to what asked, else at the top.
/// </summary>
[ParallelLimiter<Browsers>]
public class FailureTests
{
    private const string Ask = """<p><a id="go" href="/buy" plang-target="#out">buy</a></p><div id="out">shown</div>""";

    // the error beside the link, else 'none'
    private const string Beside = """
        const link = document.querySelector('#go');
        const error = [link.previousElementSibling, link.nextElementSibling].find(e => e?.classList.contains('plang-error'));
        return error ? error.textContent : 'none';
        """;

    private const string Shown = """
        const error = document.querySelector('.plang-error');
        return String(!!error) + '|' + document.querySelector('#out').textContent;
        """;

    [Test]
    public async Task AnErrorAnswered_IsShownBesideWhatAsked_AndTheNextCallFromThereTakesItAway()
    {
        await using var site = new Site().Page("/", Ask);
        var refused = await site.Error("The basket is empty");
        var bought = await site.Text("bought");
        var asked = 0;
        site.Answer("/buy", _ => asked++ == 0 ? new Reply(refused) { Status = 400 } : new Reply(bought));
        await using var page = await Page.Open(site);
        await page.Evaluate("window.logged = 0; console.error = () => window.logged++");

        await page.Click("#go");
        await Assert.That(await page.Until(
            "return String((() => {" + Beside + "})().includes('The basket is empty'))", "true")).IsEqualTo("true");
        await Assert.That(await page.Holds("return window.logged > 0")).IsTrue().Because("an error is written to the console too");

        await page.Click("#go");
        await Assert.That(await page.Until(Shown, "false|bought")).IsEqualTo("false|bought");
    }

    [Test]
    public async Task AnErrorNothingAskedFor_IsShownAtTheTopOfThePage()
    {
        await using var site = new Site().Page("/", """<h1>Shop</h1>""");
        site.Answer("/buy", await site.Error("The basket is empty"));
        await using var page = await Page.Open(site);

        await page.Evaluate("await app.goal['/buy'].call({})");

        const string top = """
            const first = document.body.firstElementChild;
            return String(first.classList.contains('plang-error') && first.textContent.includes('The basket is empty'));
            """;
        await Assert.That(await page.Until(top, "true")).IsEqualTo("true");
    }

    [Test]
    public async Task AConnectionThatFails_IsShownAsAnError()
    {
        await using var site = new Site().Page("/", Ask);
        site.Answer("/buy", _ => new Reply { Dropped = true });
        await using var page = await Page.Open(site);

        await page.Click("#go");

        await Assert.That(await page.Until("return String((() => {" + Beside + "})() !== 'none')", "true")).IsEqualTo("true");
        await Assert.That(await page.Text("return document.querySelector('#out').textContent")).IsEqualTo("shown");
    }

    [Test]
    public async Task ALineThatIsNotTheFormat_IsAnError_AndWhatWasShownStays()
    {
        await using var site = new Site().Page("/", Ask);
        site.Answer("/buy", await site.Text("kept"), "<html>not a Data</html>");
        await using var page = await Page.Open(site);

        await page.Click("#go");

        await Assert.That(await page.Until(Shown, "true|kept")).IsEqualTo("true|kept");
    }

    // the cap's size is the code's to choose, below this
    [Test]
    public async Task ALineOverTheSizeCap_IsAnError_AndWhatWasShownStays()
    {
        await using var site = new Site().Page("/", Ask);
        site.Answer("/buy", await site.Text("kept"), await site.Text(new string('x', 32 * 1024 * 1024)));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        const string shown = """
            const out = document.querySelector('#out').textContent;
            return String(!!document.querySelector('.plang-error')) + '|' + (out.length > 100 ? 'the long one' : out);
            """;
        await Assert.That(await page.Until(shown, "true|kept")).IsEqualTo("true|kept");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ASelectorThatMatchesNothing_IsAnError(bool named)
    {
        await using var site = new Site().Page("/", named
            ? Ask
            : """<p><a id="go" href="/buy" plang-target="#nowhere">buy</a></p><div id="out">shown</div>""");
        var said = await site.Text("lost");
        site.Answer("/buy", named ? await site.Call("append", "#nowhere", said) : said);
        await using var page = await Page.Open(site);

        await page.Click("#go");

        await Assert.That(await page.Until(Shown, "true|shown")).IsEqualTo("true|shown");
    }

    [Test]
    public async Task AVerbNoElementHas_IsAnError_NamingIt()
    {
        await using var site = new Site().Page("/", Ask);
        site.Answer("/buy", await site.Call("explode", "#out", await site.Text("boom")));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        const string named = """
            return String(document.querySelector('.plang-error')?.textContent.includes('explode'));
            """;
        await Assert.That(await page.Until(named, "true")).IsEqualTo("true");
        await Assert.That(await page.Text("return document.querySelector('#out').textContent")).IsEqualTo("shown");
    }

    // a refusal with nothing said is still seen
    [Test]
    public async Task AnAnswerThatSaysNothing_AndFailed_IsAnError()
    {
        await using var site = new Site().Page("/", Ask);
        await using var page = await Page.Open(site);

        await page.Click("#go");

        await Assert.That(await page.Until("return String((() => {" + Beside + "})().includes('404'))", "true")).IsEqualTo("true");
    }

    // its html would run as this site's own, beside the user's key
    [Test]
    [Arguments("undefined")]
    [Arguments("{ card: 1 }")]
    public async Task ARedirectToAnotherSite_IsAnError_AndThatSiteIsSentNothing(string data)
    {
        await using var site = new Site().Page("/", Ask);
        site.Answer("/buy", _ => new Reply { Elsewhere = "/taken" });
        site.Answer("/taken", await site.Html("<script>window.taken = true</script>"));
        await using var page = await Page.Open(site);

        await page.Evaluate($"await app.goal['/buy'].call({data})");

        await Assert.That(await page.Text(Shown)).IsEqualTo("true|shown");
        await Assert.That(await page.Holds("return window.taken === undefined")).IsTrue();
        await Assert.That(site.Requests.Count).IsEqualTo(1);
    }

    [Test]
    public async Task AnErrorWhoseAskerIsGone_IsShownOnThePage()
    {
        await using var site = new Site().Page("/", """<h1>Shop</h1><div id="wrap"><a id="go" href="/buy">buy</a></div>""");
        site.Answer("/buy", await site.Call("replace", "#wrap", await site.Text("gone")), await site.Error("card declined"));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        const string top = "return String(document.body.firstElementChild.textContent)";
        await Assert.That(await page.Until(top, "card declined")).IsEqualTo("card declined");
    }
}
