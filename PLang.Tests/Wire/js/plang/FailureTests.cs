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
        site.Answer("/buy", named ? await site.Element("append", "#nowhere", said) : said);
        await using var page = await Page.Open(site);

        await page.Click("#go");

        await Assert.That(await page.Until(Shown, "true|shown")).IsEqualTo("true|shown");
    }

    [Test]
    public async Task AVerbNoElementHas_IsAnError_NamingIt()
    {
        await using var site = new Site().Page("/", Ask);
        site.Answer("/buy", await site.Element("explode", "#out", await site.Text("boom")));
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
        site.Answer("/buy", await site.Element("replace", "#wrap", await site.Text("gone")), await site.Error("card declined"));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        const string top = "return String(document.body.firstElementChild.textContent)";
        await Assert.That(await page.Until(top, "card declined")).IsEqualTo("card declined");
    }

    // the asker inside the part it updates: the write that takes it away doesn't take the error's place too
    [Test]
    [Arguments("before")]
    [Arguments("after")]
    [Arguments("element")]
    public async Task AnErrorOfAnAnswerThatReplacesItsAsker_IsSeenOnce_UntilTheNextAsk(string way)
    {
        const string cart = """<a id="go" href="/add" plang-target="#cart">add</a>""";
        await using var site = new Site().Page("/", $"""<h1>Shop</h1><div id="cart">{cart}</div>""");
        var error = await site.Error("out of stock");
        var updated = await site.Html("<p>updated</p>" + cart);
        if (way == "element") updated = await site.Element("replace", "#cart", updated);
        var asked = 0;
        site.Answer("/add", _ => asked++ > 0 ? new Reply(updated) : way == "after" ? new Reply(updated, error) : new Reply(error, updated));
        await using var page = await Page.Open(site);
        const string shown = """
            return [...document.querySelectorAll('.plang-error')].map(e => e.textContent).join() + '|' + !!document.querySelector('#cart p');
            """;

        await page.Click("#go");
        await Assert.That(await page.Until(shown, "out of stock|true")).IsEqualTo("out of stock|true");
        await page.Click("#go");
        await Assert.That(await page.Until(shown, "|true")).IsEqualTo("|true");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TheErrorsOfAnAnswer_ReadInTheOrderTheyWereSaid(bool paged)
    {
        await using var site = new Site().Page("/", paged ? """<a id="go" href="/buy">buy</a>""" : Ask);
        site.Answer("/buy", await site.Error("first"), await site.Error("second"), await site.Text("bought"), await site.Error("third"));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        const string shown = "return [...document.querySelectorAll('.plang-error')].map(e => e.textContent).join()";
        await Assert.That(await page.Until(shown, "first,second,third")).IsEqualTo("first,second,third");
    }

    [Test]
    public async Task AnErrorTheNextAskCleared_NeverComesBack()
    {
        var rest = new TaskCompletionSource();
        await using var site = new Site().Page("/", Ask);
        var error = await site.Error("out of stock");
        var late = await site.Text("late");
        var bought = await site.Text("bought");
        var asked = 0;
        site.Answer("/buy", _ => asked++ == 0 ? new Reply(error, late) { Rest = rest.Task } : new Reply(bought));
        await using var page = await Page.Open(site);

        await page.Click("#go");
        await Assert.That(await page.Until(Shown, "true|shown")).IsEqualTo("true|shown");
        await page.Click("#go");
        await Assert.That(await page.Until(Shown, "false|bought")).IsEqualTo("false|bought");
        rest.SetResult();
        await Task.Delay(300);

        await Assert.That(await page.Holds("return document.querySelector('.plang-error') === null")).IsTrue();
    }

    private const string Errors = "return [...document.querySelectorAll('.plang-error')].map(e => e.textContent).join()";

    private const string Cart = """<a id="go" href="/add" plang-target="#cart">add</a>""";

    [Test]
    public async Task AnEventThatFails_OfACallInAnAnswer_IsSeen_ThoughALineReplacesTheAsker()
    {
        await using var site = new Site().Page("/", $"""<h1>Shop</h1><div id="cart">{Cart}</div>""");
        site.Answer("/add", await site.Goal("/x", "id", await site.Text("five")), await site.Html("<p>updated</p>" + Cart));
        await using var page = await Page.Open(site);
        await page.Evaluate("app.goal['/x'].on.call.before(() => { throw new Error('not today'); })");

        await page.Click("#go");
        await Assert.That(await page.Until("return String(!!document.querySelector('#cart p'))", "true")).IsEqualTo("true");

        await Assert.That(await page.Until(Errors, "Error: not today")).IsEqualTo("Error: not today");
    }

    // a script of the part holds the answer; the error is seen meanwhile, and the ask that clears it clears it for good
    [Test]
    public async Task AnErrorClearedWhileAPartsScriptLoads_NeverComesBack()
    {
        var rest = new TaskCompletionSource();
        await using var site = new Site().Script("/slow.js", "window.ran = 1", rest.Task)
            .Page("/", $"""<h1>Shop</h1><a id="other" href="/other" plang-target="#out">other</a><p id="out"></p><div id="cart">{Cart}</div>""");
        site.Answer("/add", await site.Error("out of stock"), await site.Html("""<p>updated</p><script src="/slow.js"></script>""" + Cart));
        site.Answer("/other", await site.Text("other"));
        await using var page = await Page.Open(site);

        await page.Click("#go");
        await Assert.That(await page.Until("return String(!!document.querySelector('#cart p'))", "true")).IsEqualTo("true");
        await Assert.That(await page.Until(Errors, "out of stock")).IsEqualTo("out of stock");
        await page.Click("#other");
        await Assert.That(await page.Until(Errors, "")).IsEqualTo("");
        rest.SetResult();
        await Assert.That(await page.Until("return String(window.ran)", "1")).IsEqualTo("1");
        await Task.Delay(300);

        await Assert.That(await page.Text(Errors)).IsEqualTo("");
    }

    [Test]
    public async Task APartBetweenAnAskerAndItsError_DoesntPartThem()
    {
        await using var site = new Site().Page("/", Ask);
        site.Answer("/buy", await site.Error("out of stock"), await site.Element("after", "#go", await site.Html("<span>part</span>")));
        await using var page = await Page.Open(site);

        for (var asked = 1; asked <= 3; asked++)
        {
            await page.Click("#go");
            await Assert.That(await page.Until("return String(document.querySelectorAll('span').length)", asked.ToString())).IsEqualTo(asked.ToString());
            await Assert.That(await page.Text(Errors)).IsEqualTo("out of stock");
        }
    }

    [Test]
    public async Task ErrorsOnThePage_ReadInTheirOrder_WhateverIsPutBeforeThem()
    {
        await using var site = new Site().Page("/", "<h1>Shop</h1>");
        site.Answer("/buy", await site.Error("first"), await site.Element("prepend", "body", await site.Html("<p>part</p>")), await site.Error("second"));
        await using var page = await Page.Open(site);

        await page.Evaluate("await app.goal['/buy'].call()");

        await Assert.That(await page.Text(Errors)).IsEqualTo("first,second");
    }

    // another element's ask, and one the page's own code makes, leave it
    [Test]
    public async Task AnError_StaysUntilWhatAskedAsksAgain()
    {
        await using var site = new Site().Page("/", Ask + """<a id="other" href="/other">other</a>""");
        site.Answer("/buy", await site.Error("out of stock"));
        site.Answer("/other", await site.Element("replace", "#out", await site.Text("other")));
        await using var page = await Page.Open(site);

        await page.Click("#go");
        await Assert.That(await page.Until(Errors, "out of stock")).IsEqualTo("out of stock");
        await page.Click("#other");
        await Assert.That(await page.Until(Shown, "true|other")).IsEqualTo("true|other");
        await page.Evaluate("await app.goal['/other'].call()");

        await Assert.That(await page.Text(Errors)).IsEqualTo("out of stock");
    }

    // a part that loads more by itself is no ask of the person's
    [Test]
    public async Task AScriptOfAPart_ThatCallsAGoal_LeavesTheAnswersError()
    {
        await using var site = new Site().Page("/", $"""<h1>Shop</h1><p id="out"></p><div id="cart">{Cart}</div>""");
        site.Answer("/add", await site.Error("out of stock"), await site.Html("<script>app.goal['/more'].call()</script>" + Cart));
        site.Answer("/more", await site.Element("replace", "#out", await site.Text("more")));
        await using var page = await Page.Open(site);

        await page.Click("#go");
        await Assert.That(await page.Until("return document.querySelector('#out').textContent", "more")).IsEqualTo("more");

        await Assert.That(await page.Text(Errors)).IsEqualTo("out of stock");
    }

    // what a before asked is part of the same ask: its error isn't cleared by what comes after it
    [Test]
    public async Task AnErrorOfWhatABeforeAsked_StaysSeen()
    {
        await using var site = new Site().Page("/", """<form id="f" action="/buy" method="post" plang-target="#out"></form><p id="out"></p>""");
        site.Answer("/check", await site.Error("check failed"));
        site.Answer("/buy", await site.Text("bought"));
        await using var page = await Page.Open(site);

        await page.Evaluate("""
            app.screen.element['#f'].on.submit.before(async () => { await app.goal['/check'].call(); });
            document.querySelector('#f').requestSubmit();
            """);
        await Assert.That(await page.Until("return document.querySelector('#out').textContent", "bought")).IsEqualTo("bought");

        await Assert.That(await page.Text(Errors)).IsEqualTo("check failed");
    }

    // the part is new, and what an earlier answer said of the old one isn't about it
    [Test]
    public async Task AnErrorInAPartALaterAnswerReplaces_GoesWithIt()
    {
        await using var site = new Site().Page("/", $"""<h1>Shop</h1><div id="cart">{Cart}</div><a id="other" href="/other" plang-target="#cart">other</a>""");
        site.Answer("/add", await site.Error("out of stock"));
        site.Answer("/other", await site.Text("emptied"));
        await using var page = await Page.Open(site);

        await page.Click("#go");
        await Assert.That(await page.Until(Errors, "out of stock")).IsEqualTo("out of stock");
        await page.Click("#other");
        await Assert.That(await page.Until("return document.querySelector('#cart').textContent", "emptied")).IsEqualTo("emptied");

        await Assert.That(await page.Text(Errors)).IsEqualTo("");
    }

    // the answer's part stands beside its asker; its script writes what holds them both, and the error, anew
    [Test]
    [Arguments("<script>document.querySelector('#box').innerHTML = 'new'</script>")]
    [Arguments("""<script src="data:text/javascript,document.querySelector('%23box').innerHTML='new'"></script>""")]
    public async Task AnErrorAScriptOfTheAnswerTakesAway_IsSeen(string script)
    {
        await using var site = new Site().Page("/", $"""<h1>Shop</h1><div id="box">{Cart}<div id="cart"></div></div>""");
        site.Answer("/add", await site.Error("out of stock"), await site.Html(script));
        await using var page = await Page.Open(site);

        await page.Click("#go");
        await Assert.That(await page.Until("return document.querySelector('#box').textContent", "new")).IsEqualTo("new");

        await Assert.That(await page.Until(Errors, "out of stock")).IsEqualTo("out of stock");
    }

    [Test]
    [Arguments("", "out of stock")]
    [Arguments("throw new Error('late');", "out of stock,Error: late")]
    public async Task AnErrorAnEventOfTheAnswerTakesAway_IsSeen_BeforeTheEventsOwn(string more, string expected)
    {
        await using var site = new Site().Page("/", $"""<h1>Shop</h1><div id="box"><div id="cart">{Cart}</div></div>""");
        site.Answer("/add", await site.Error("out of stock"), await site.Goal("/x", "id", await site.Text("five")));
        site.Answer("/x");
        await using var page = await Page.Open(site);
        await page.Evaluate("app.goal['/x'].on.call.after(() => { document.querySelector('#box').innerHTML = 'new'; " + more + " })");

        await page.Click("#go");
        await Assert.That(await page.Until("return document.querySelector('#box').textContent", "new")).IsEqualTo("new");

        await Assert.That(await page.Until(Errors, expected)).IsEqualTo(expected);
    }

    // back is the person's ask: it takes away what stands on the page. What the page's code asks takes away its own alone
    [Test]
    public async Task BackIsThePersonsAsk_AndACallOfThePagesCodeIsNot()
    {
        await using var site = new Site().Page("/", """<a id="shop" href="/shop">shop</a>""");
        site.Answer("/shop", await site.Html($"""<h1>Shop</h1><p id="out"></p><div id="cart">{Cart}</div>"""));
        site.Answer("/add", await site.Text("gone"), await site.Error("out of stock"));
        site.Answer("/", await site.Error("back refused"));
        site.Answer("/poll", await site.Error("poll refused"));
        await using var page = await Page.Open(site);

        await page.Click("#shop");
        await Assert.That(await page.Until("return String(!!document.querySelector('#go'))", "true")).IsEqualTo("true");
        await page.Click("#go");
        await Assert.That(await page.Until(Errors, "out of stock")).IsEqualTo("out of stock");
        await page.Evaluate("history.back()");
        await Assert.That(await page.Until(Errors, "back refused")).IsEqualTo("back refused");
        await page.Evaluate("await app.goal['/poll'].call(); await app.goal['/poll'].call()");

        await Assert.That(await page.Text(Errors)).IsEqualTo("back refused,poll refused");
    }
}
