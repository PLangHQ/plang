namespace PLang.Tests.Js;

/// <summary>A page's own code around what plang.js does itself: only <c>return false</c> before stops it, and after runs
/// when it is done.</summary>
[ParallelLimiter<Browsers>]
public class BeforeAfterTests
{
    // what a before returns: the first alone stops
    private const string Returns = "const returns = [false, undefined, null, 0, '', true];";

    private static string Each(string html)
        => string.Join("", Enumerable.Range(0, 6).Select(i => html.Replace("#", i.ToString())));

    private const string Went = "/g1,/g2,/g3,/g4,/g5";

    private static async Task<Site> Answering()
    {
        var site = new Site();
        for (var i = 0; i < 6; i++) site.Answer($"/g{i}", await site.Element("append", "#out", await site.Text(i.ToString())));
        return site;
    }

    private static async Task Sent(Site site)
    {
        await site.Request(5);
        await Task.Delay(300);
        await Assert.That(string.Join(",", site.Requests.Select(r => r.Path).Order())).IsEqualTo(Went);
    }

    [Test]
    public async Task ASubmitsBefore_StopsItOnFalseAlone()
    {
        await using var site = await Answering();
        site.Page("/", Each("""<form id="f#" action="/g#" method="post" plang-target="#out"></form>""") + """<p id="out"></p>""");
        await using var page = await Page.Open(site);

        await page.Evaluate(Returns + """
            returns.forEach((answer, i) => app.screen.element['#f' + i].on.submit.before(() => answer));
            returns.forEach((_, i) => document.querySelector('#f' + i).requestSubmit());
            """);

        await Sent(site);
    }

    // a click that is stopped is no load by the browser either
    [Test]
    public async Task AClicksBefore_StopsItOnFalseAlone()
    {
        await using var site = await Answering();
        site.Page("/", Each("""<a id="a#" href="/g#" plang-target="#out">#</a>""") + """<p id="out"></p>""");
        await using var page = await Page.Open(site);

        await page.Evaluate(Returns + """
            window.marker = 'same page';
            returns.forEach((answer, i) => app.screen.element['#a' + i].on.click.before(() => answer));
            returns.forEach((_, i) => document.querySelector('#a' + i).click());
            """);

        await Sent(site);
        await Assert.That(await page.Text("return String(window.marker) + '|' + location.pathname")).IsEqualTo("same page|/");
    }

    [Test]
    public async Task AGoalCallsBefore_StopsItOnFalseAlone()
    {
        await using var site = await Answering();
        site.Page("/", """<p id="out"></p>""");
        await using var page = await Page.Open(site);

        await page.Evaluate(Returns + """
            for (const [i, answer] of returns.entries()) {
                app.goal['/g' + i].on.call.before(() => answer);
                await app.goal['/g' + i].call();
            }
            """);

        await Sent(site);
    }

    // in place of plang's own showing: the page's code is handed the error
    [Test]
    public async Task AnErrorShowsBefore_StopsItOnFalseAlone()
    {
        await using var site = new Site().Page("/", "");
        site.Answer("/e", await site.Error("card declined"));
        await using var page = await Page.Open(site);

        var said = await page.Text(Returns + """
            let answer, seen;
            app.type.error.on.show.before(error => { seen = error.message; return answer; });
            const shown = [];
            for (answer of returns) {
                seen = null;
                await app.goal['/e'].call();
                shown.push(seen + ':' + document.querySelectorAll('.plang-error').length);
            }
            return shown.join();
            """);

        await Assert.That(said).IsEqualTo("card declined:0," + string.Join(",", Enumerable.Repeat("card declined:1", 5)));
    }

    [Test]
    public async Task After_RunsWhenItIsDone_AClickAndAnErrorShown()
    {
        await using var site = new Site().Page("/", """
            <a id="a" href="/said" plang-target="#out">said</a><button id="b" type="button">b</button><p id="out"></p>
            """);
        site.Answer("/said", await site.Text("found"));
        site.Answer("/e", await site.Error("card declined"));
        await using var page = await Page.Open(site);

        await page.Evaluate("""
            window.ran = [];
            app.screen.element['#a'].on.click.after(() => ran.push('click:' + document.querySelector('#out').textContent));
            app.screen.element['#b'].on.click.after(() => ran.push('button'));
            app.type.error.on.show.after(() => ran.push('error:' + !!document.querySelector('.plang-error')));
            document.querySelector('#a').click();
            """);
        await Assert.That(await page.Until("return ran.join()", "click:found")).IsEqualTo("click:found");

        await page.Click("#b");
        await Assert.That(await page.Until("return ran.join()", "click:found,button")).IsEqualTo("click:found,button");

        await page.Evaluate("await app.goal['/e'].call()");
        await Assert.That(await page.Until("return ran.join()", "click:found,button,error:true"))
            .IsEqualTo("click:found,button,error:true");
    }

    // what the browser does itself goes on as soon as the click is handled, so the answer false has to reach it at once; what is around
    // the element is clicked too
    [Test]
    public async Task AClicksBefore_StopsWhatTheBrowserDoesItself_AndALinkInside()
    {
        await using var site = new Site().Page("/", """
            <input id="stopped" type="checkbox"><input id="on" type="checkbox">
            <div id="card"><a id="inside" href="/inside">inside</a></div>
            """);
        await using var page = await Page.Open(site);

        var said = await page.Text("""
            app.screen.element['#stopped'].on.click.before(() => false);
            app.screen.element['#on'].on.click.before(() => undefined);
            app.screen.element['#card'].on.click.before(() => false);
            for (const id of ['stopped', 'on', 'inside']) document.getElementById(id).click();
            await new Promise(done => setTimeout(done, 300));
            return document.querySelector('#stopped').checked + '|' + document.querySelector('#on').checked;
            """);

        await Assert.That(said).IsEqualTo("false|true");
        await Assert.That(site.Requests.Count).IsEqualTo(0);
    }

    // the error is never lost to the code around it, and that code's own failure asks it no second time
    [Test]
    public async Task AnErrorShowsBefore_ThatThrows_ShowsTheErrorAndItsOwn()
    {
        await using var site = new Site().Page("/", "");
        site.Answer("/e", await site.Error("card declined"));
        await using var page = await Page.Open(site);

        var said = await page.Text("""
            let ran = 0;
            app.type.error.on.show.before(() => { ran++; throw 'no toast'; });
            await app.goal['/e'].call();
            return ran + '|' + [...document.querySelectorAll('.plang-error')].map(e => e.textContent).join('|');
            """);

        await Assert.That(said).IsEqualTo("1|card declined|no toast");
    }

    // a guard that breaks lets nothing through
    [Test]
    public async Task AClicksBefore_ThatThrows_StopsWhatTheBrowserDoesItself()
    {
        await using var site = new Site().Page("/", """<input id="box" type="checkbox">""");
        await using var page = await Page.Open(site);

        var said = await page.Text("""
            app.screen.element['#box'].on.click.before(() => { throw 'no'; });
            document.querySelector('#box').click();
            await new Promise(done => setTimeout(done, 200));
            return document.querySelector('#box').checked + '|' + document.querySelector('.plang-error')?.textContent;
            """);

        await Assert.That(said).IsEqualTo("false|no");
    }

    // it takes away what a before put there, a spinner, so it runs when the moment failed too
    [Test]
    public async Task After_RunsWhenTheMomentFailed()
    {
        await using var site = new Site().Page("/", "");
        await using var page = await Page.Open(site);

        var said = await page.Text("""
            let ran = 0;
            app.goal['/own'].on.call.before(() => { throw 'own'; });
            app.goal['/own'].on.call.after(() => { ran++; });
            await app.goal['/own'].call();
            return String(ran);
            """);

        await Assert.That(said).IsEqualTo("1");
    }
}
