namespace PLang.Tests.Js;

/// <summary>Where an answer lands, and how it is shown.</summary>
[ParallelLimiter<Browsers>]
public class ShowTests
{
    private const string Out = """<div id="out"></div>""";

    [Test]
    public async Task AnAnswerNamingNoElement_LandsInPlangTarget_OneOrMany()
    {
        await using var site = new Site().Page("/", """
            <a id="one" href="/one" plang-target="#list">one</a><a id="many" href="/many" plang-target=".cart, #total">many</a>
            <div id="list"></div><div class="cart"></div><div class="cart"></div><div id="total"></div>
            """);
        site.Answer("/one", await site.Text("chairs"));
        site.Answer("/many", await site.Text("3"));
        await using var page = await Page.Open(site);
        const string said = "return [...document.querySelectorAll('#list, .cart, #total')].map(e => e.textContent).join()";

        await page.Click("#one");
        await Assert.That(await page.Until(said, "chairs,,,")).IsEqualTo("chairs,,,");
        await page.Click("#many");
        await Assert.That(await page.Until(said, "chairs,3,3,3")).IsEqualTo("chairs,3,3,3");
        await Assert.That(await page.Text("return location.pathname")).IsEqualTo("/");
    }

    [Test]
    public async Task WithNoTarget_ItIsThePage_TheAddressChanges_AndBackAndForwardAskAgain()
    {
        await using var site = new Site().Page("/", """<a id="about" href="/about">about</a>""", "Home");
        site.Answer("/about", await site.Html("<html><head><title>About</title></head><body><h1>About us</h1></body></html>"));
        site.Answer("/", await site.Html("<html><head><title>Home again</title></head><body><h1>Welcome back</h1></body></html>"));
        await using var page = await Page.Open(site);
        const string shown = "return [document.title, document.querySelector('h1')?.textContent, location.pathname].join('|')";

        await page.Click("#about");
        await Assert.That(await page.Until(shown, "About|About us|/about")).IsEqualTo("About|About us|/about");

        await page.Evaluate("history.back()");
        await Assert.That(await page.Until(shown, "Home again|Welcome back|/")).IsEqualTo("Home again|Welcome back|/");

        await page.Evaluate("history.forward()");
        await Assert.That(await page.Until(shown, "About|About us|/about")).IsEqualTo("About|About us|/about");
        await Assert.That(string.Join(",", site.Requests.Select(r => r.Path))).IsEqualTo("/about,/,/about");
    }

    // the element record names its element and its verb, replace when it says none; a part leaves the address
    [Test]
    [Arguments(null, """<ul id="list"><li>new</li></ul>""")]
    [Arguments("replace", """<ul id="list"><li>new</li></ul>""")]
    [Arguments("append", """<ul id="list"><li>old</li><li>new</li></ul>""")]
    [Arguments("prepend", """<ul id="list"><li>new</li><li>old</li></ul>""")]
    [Arguments("before", """<li>new</li><ul id="list"><li>old</li></ul>""")]
    [Arguments("after", """<ul id="list"><li>old</li></ul><li>new</li>""")]
    public async Task AWrite_LandsItsWay_AndTheAddressStays(string? verb, string expected)
    {
        await using var site = new Site().Page("/",
            """<a id="go" href="/add">go</a><div id="wrap"><ul id="list"><li>old</li></ul></div>""");
        site.Answer("/add", await site.Element(verb, "#list", await site.Html("<li>new</li>")));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        await Assert.That(await page.Until("return document.querySelector('#wrap').innerHTML", expected)).IsEqualTo(expected);
        await Assert.That(await page.Text("return location.pathname")).IsEqualTo("/");
    }

    [Test]
    public async Task AnAppendedElement_WhoseIdIsThere_ReplacesItWhereItStands()
    {
        await using var site = new Site().Page("/",
            """<a id="go" href="/add">go</a><ul id="list"><li id="a">1</li><li id="b">2</li></ul>""");
        site.Answer("/add", await site.Element("append", "#list", await site.Html("""<li id="a">3</li>""")));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        const string expected = """<li id="a">3</li><li id="b">2</li>""";
        await Assert.That(await page.Until("return document.querySelector('#list').innerHTML", expected)).IsEqualTo(expected);
    }

    [Test]
    public async Task EachLine_IsShownAsItArrives()
    {
        var rest = new TaskCompletionSource();
        await using var site = new Site().Page("/", """<a id="go" href="/count">go</a><ul id="list"></ul>""");
        var one = await site.Element("append", "#list", await site.Html("<li>one</li>"));
        var two = await site.Element("append", "#list", await site.Html("<li>two</li>"));
        site.Answer("/count", _ => new Reply(one, two) { Rest = rest.Task });
        await using var page = await Page.Open(site);
        const string said = "return document.querySelector('#list').textContent";

        await page.Click("#go");
        var first = await page.Until(said, "one");
        rest.SetResult();

        await Assert.That(first).IsEqualTo("one");
        await Assert.That(await page.Until(said, "onetwo")).IsEqualTo("onetwo");
    }

    [Test]
    public async Task ScriptsInHtml_Run()
    {
        await using var site = new Site().Page("/", """<a id="go" href="/part" plang-target="#out">go</a>""" + Out);
        site.Answer("/part", await site.Html("<p>part</p><script>window.ran = (window.ran || 0) + 1</script>"));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        await Assert.That(await page.Until("return String(window.ran)", "1")).IsEqualTo("1");
    }

    [Test]
    public async Task AText_IsShownAsItsCharacters_NeverAsHtml()
    {
        const string text = "<b>bold</b><img src=x onerror=\"window.ran = 1\"><script>window.ran = 1</script>";
        await using var site = new Site().Page("/", """<a id="go" href="/said" plang-target="#out">go</a>""" + Out);
        site.Answer("/said", await site.Text(text));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        await Assert.That(await page.Until("return document.querySelector('#out').textContent", text)).IsEqualTo(text);
        await Task.Delay(200);
        await Assert.That(await page.Text("return document.querySelector('#out').children.length + '|' + String(window.ran)"))
            .IsEqualTo("0|undefined");
    }

    // the lines of one answer are one content: the first takes the place of what is there, the next stands behind it
    [Test]
    public async Task TheLinesOfAnAnswer_StandTogetherInItsPlace()
    {
        await using var site = new Site().Page("/", """<a id="go" href="/said" plang-target="#out">go</a><div id="out">old</div>""");
        site.Answer("/said", await site.Text("one"), await site.Text("two"));
        await using var page = await Page.Open(site);

        await page.Click("#go");
        await Assert.That(await page.Until("return document.querySelector('#out').textContent", "onetwo")).IsEqualTo("onetwo");
        await page.Click("#go");
        await site.Request(2);
        await Task.Delay(300);
        await Assert.That(await page.Text("return document.querySelector('#out').textContent")).IsEqualTo("onetwo");
    }

    [Test]
    public async Task APageAskedForEarlier_NeverTakesThePlaceOfTheLater()
    {
        var rest = new TaskCompletionSource();
        await using var site = new Site().Page("/", """<a id="slow" href="/slow">slow</a><a id="fast" href="/fast">fast</a>""");
        // the first line shows nothing, so the page comes with the second
        var nothing = await site.Element("append", "body", await site.Text(""));
        var slow = await site.Text("the slow page");
        site.Answer("/slow", _ => new Reply(nothing, slow) { Rest = rest.Task });
        site.Answer("/fast", await site.Text("the fast page"));
        await using var page = await Page.Open(site);
        const string shown = "return document.body.textContent.trim() + '|' + location.pathname";

        await page.Evaluate("document.querySelector('#slow').click(); document.querySelector('#fast').click()");
        await Assert.That(await page.Until(shown, "the fast page|/fast")).IsEqualTo("the fast page|/fast");
        rest.SetResult();
        await Task.Delay(300);

        await Assert.That(await page.Text(shown)).IsEqualTo("the fast page|/fast");
    }

    // the browser says a step to a section as it says back and forward
    [Test]
    public async Task AStepToASection_AsksForNothing()
    {
        await using var site = new Site().Page("/", """<a id="go" href="#reviews">go</a><h2 id="reviews">Reviews</h2>""");
        await using var page = await Page.Open(site);

        await page.Click("#go");
        await Assert.That(await page.Until("return location.hash", "#reviews")).IsEqualTo("#reviews");
        await page.Evaluate("history.back()");
        await Assert.That(await page.Until("return location.hash", "")).IsEqualTo("");
        await Task.Delay(300);

        await Assert.That(site.Requests.Count).IsEqualTo(0);
    }

    // as a direct load: one from elsewhere holds the next back, a module waits for them all, one that isn't run holds none
    [Test]
    public async Task ScriptsInHtml_RunInTheirOrder()
    {
        await using var site = new Site().Page("/", """<a id="go" href="/part" plang-target="#out">go</a>""" + Out);
        site.Answer("/part", await site.Html("""
            <script type="module">window.ran.push('module')</script>
            <script type="application/json" src="data:application/json,1"></script>
            <script nomodule src="data:text/javascript,window.ran.push('old')"></script>
            <script for="window" event="x" src="data:text/javascript,window.ran.push('never')"></script>
            <script src="data:text/javascript,window.ran=['lib']"></script>
            <script>window.ran.push('inline')</script>
            <script src="data:text/javascript,window.ran.push('next')"></script>
            <script>window.ran.push('last')</script>
            """));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        const string expected = "lib,inline,next,last,module";
        await Assert.That(await page.Until("return String(window.ran)", expected)).IsEqualTo(expected);
    }

    // back and forward move the address before anything is asked
    [Test]
    public async Task APageWhoseAddressWasLeft_IsNotShown()
    {
        var rest = new TaskCompletionSource();
        await using var site = new Site().Page("/", """<a id="about" href="/about">about</a>""");
        site.Answer("/about", await site.Text("about us"));
        // the first line shows nothing, so the page comes with the second
        var nothing = await site.Element("append", "body", await site.Text(""));
        var home = await site.Text("home");
        site.Answer("/", _ => new Reply(nothing, home) { Rest = rest.Task });
        await using var page = await Page.Open(site);
        const string shown = "return document.body.textContent.trim() + '|' + location.pathname";

        await page.Click("#about");
        await Assert.That(await page.Until(shown, "about us|/about")).IsEqualTo("about us|/about");
        await page.Evaluate("history.back()");
        await site.Request(2);
        await page.Evaluate("history.forward()");
        await Assert.That(await page.Until(shown, "about us|/about")).IsEqualTo("about us|/about");
        rest.SetResult();
        await Task.Delay(300);

        await Assert.That(await page.Text(shown)).IsEqualTo("about us|/about");
    }

    [Test]
    public async Task APageAskedForAtASection_IsShownThere_AndTheSectionIsNeverSent()
    {
        await using var site = new Site().Page("/", """<a id="go" href="/about#100%">go</a>""");
        site.Answer("/about", await site.Html("""<div style="height:5000px"></div><h2 id="100%">All</h2><script>window.ran = 1</script>"""));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        await Assert.That(await page.Until("return String(scrollY > 1000 && window.ran === 1)", "true")).IsEqualTo("true");
        await Assert.That((await site.Request()).Contract).IsEqualTo($"plang request GET {page.At("/about")}");
        await Assert.That(await page.Text("return String(document.querySelector('.plang-error'))")).IsEqualTo("null");
    }

    // the browser never says it has run one that is gone, so what waited for it would never show
    [Test]
    public async Task AScriptAnotherTookAway_HoldsNothingBack()
    {
        await using var site = new Site().Page("/", """<a id="go" href="/part" plang-target="#out">go</a>""" + Out);
        site.Answer("/part", await site.Html("""
            <script>document.querySelector('#gone').remove()</script><script id="gone" src="data:text/javascript,1"></script>
            """), await site.Text("next"));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        const string said = "return String(document.querySelector('#out').textContent.includes('next'))";
        await Assert.That(await page.Until(said, "true")).IsEqualTo("true");
    }

    // what is left of an earlier answer, a line or its error, is no part of the page that came after
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TheRestOfAnEarlierAnswer_IsNotPutOnALaterPage(bool failed)
    {
        var rest = new TaskCompletionSource();
        await using var site = new Site().Page("/", """<a id="slow" href="/slow">slow</a>""");
        var first = failed ? await site.Error("slow one") : await site.Text("slow one");
        // a write that names its element lands on any page, and brings no error of its answer along
        var second = failed ? await site.Element("append", "body", await site.Text("")) : await site.Text("slow two");
        site.Answer("/slow", _ => new Reply(first, second) { Rest = rest.Task });
        site.Answer("/fast", await site.Text("the fast page"));
        await using var page = await Page.Open(site);
        const string shown = "return document.body.textContent.trim()";

        await page.Click("#slow");
        await Assert.That(await page.Until("return String(document.body.textContent.includes('slow one'))", "true")).IsEqualTo("true");
        // as a script of the page asks: the error of the link isn't cleared by it, it goes with the page
        await page.Evaluate("await app.goal['/fast'].call()");
        await Assert.That(await page.Text(shown)).IsEqualTo("the fast page");
        rest.SetResult();
        await Task.Delay(300);

        await Assert.That(await page.Text(shown)).IsEqualTo("the fast page");
    }

    // a form is found and written to by what it is, whatever its inputs are named
    [Test]
    public async Task AForm_IsWrittenTo_AndReplacedByItsId_WhateverItsInputsAreNamed()
    {
        const string names = """<input name="id" value="7"><input name="append"><input name="querySelector"><input name="replaceWith">""";
        await using var site = new Site().Page("/", $"""
            <a id="go" href="/add">go</a><form id="list">{names}</form><div id="rows"><form id="row1">{names}</form><p>last</p></div>
            """);
        site.Answer("/add",
            await site.Element("append", "#rows", await site.Html($"""<form id="row1">{names}<b>new</b></form>""")),
            await site.Element("append", "#list", await site.Html("<i>written</i>")));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        const string shown = """
            return [...document.querySelectorAll('#rows > *')].map(e => e.outerHTML.slice(1, 5).trim()).join() + '|'
                + document.querySelectorAll('#rows b').length + '|' + document.querySelectorAll('#list > i').length;
            """;
        await Assert.That(await page.Until(shown, "form,p>la|1|1")).IsEqualTo("form,p>la|1|1");
    }

    [Test]
    public async Task ALastLine_ThatEndsWithNoNewline_IsShown()
    {
        await using var site = new Site().Page("/", """<a id="go" href="/said" plang-target="#out">go</a>""" + Out);
        var said = await site.Text("whole");
        site.Answer("/said", _ => new Reply(said) { Unended = true });
        await using var page = await Page.Open(site);

        await page.Click("#go");

        await Assert.That(await page.Until("return document.querySelector('#out').textContent", "whole")).IsEqualTo("whole");
    }
}
