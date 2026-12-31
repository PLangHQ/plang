namespace PLang.Tests.Js;

/// <summary>A click with a before that has to be waited for: the browser does nothing by itself until every before has passed,
/// and then what it would have done.</summary>
[ParallelLimiter<Browsers>]
public class HeldClickTests
{
    private const string Body = """
        <a id="bind" href="/bind" plang-target="#ready">bind</a><p id="ready"></p>
        <form id="f" action="/order" method="post" plang-target="#ready"><input id="name" name="name"><button id="send"><span id="icon">send</span></button></form>
        <input id="box" type="checkbox"><a id="out" href="/file" rel="external"><b id="mark">file</b></a>
        """;

    private const string Ready = "return document.querySelector('#ready').textContent";

    private static string Paths(Site site) => string.Join(",", site.Requests.Select(r => r.Path));

    // /check is asked before a click on `element`: it answers when `rest` is done, with an error when it refuses
    private static async Task<Page> Checked(Site site, string element, bool refuses, Task rest)
    {
        var nothing = await site.Element("append", "body", await site.Text(""));
        var line = refuses ? await site.Error("refused") : nothing;
        site.Answer("/check", _ => new Reply(nothing, line) { Rest = rest });
        site.Answer("/order", await site.Text("ordered"));
        site.Answer("/bind", await site.Event(element, "click", await site.Goal("/check")), await site.Text("bound"));
        var page = await Page.Open(site);
        await page.Click("#bind");
        await Assert.That(await page.Until(Ready, "bound")).IsEqualTo("bound");
        return page;
    }

    [Test]
    [Arguments("mouse", "#send", false)]
    [Arguments("mouse", "#send", true)]
    [Arguments("enter", "#send", true)]
    [Arguments("mouse", "body", true)]
    public async Task ASubmitButton_SendsWhenTheBeforeHasPassed_AndNotWhenItFails(string how, string element, bool refuses)
    {
        var rest = new TaskCompletionSource();
        await using var site = new Site().Page("/", Body);
        await using var page = await Checked(site, element, refuses, rest.Task);

        if (how == "mouse") await page.Press("#icon");
        else await page.Enter("#name");
        await site.Request(2);
        await Task.Delay(300);
        await Assert.That(Paths(site)).IsEqualTo("/bind,/check");
        rest.SetResult();

        if (!refuses) await Assert.That(await page.Until(Ready, "ordered")).IsEqualTo("ordered");
        await Task.Delay(300);
        await Assert.That(Paths(site)).IsEqualTo(refuses ? "/bind,/check" : "/bind,/check,/order");
    }

    // bound after the server's, and asked when that is done
    [Test]
    public async Task ThePagesOwnBefore_StopsIt_AfterOneThatWaited()
    {
        await using var site = new Site().Page("/", Body);
        await using var page = await Checked(site, "#send", false, Task.CompletedTask);
        await page.Evaluate("window.asked = 0; app.screen.element['#send'].on.click.before(() => { asked++; return false; })");

        await page.Press("#send");

        await Assert.That(await page.Until("return String(asked)", "1")).IsEqualTo("1");
        await Task.Delay(300);
        await Assert.That(Paths(site)).IsEqualTo("/bind,/check");
    }

    // one click, to the page's own code too
    [Test]
    [Arguments(false, "true|1|1")]
    [Arguments(true, "false|0|1")]
    public async Task ACheckbox_ChangesWhenTheBeforeHasPassed_AndNotWhenItFails(bool refuses, string expected)
    {
        var rest = new TaskCompletionSource();
        await using var site = new Site().Page("/", Body);
        await using var page = await Checked(site, "#box", refuses, rest.Task);
        await page.Evaluate("""
            window.changed = 0; window.clicked = 0;
            document.querySelector('#box').addEventListener('change', () => changed++);
            document.querySelector('#box').addEventListener('click', () => clicked++);
            """);
        const string shown = "return document.querySelector('#box').checked + '|' + changed + '|' + clicked";

        await page.Press("#box");
        await site.Request(2);
        await Assert.That(await page.Text(shown)).IsEqualTo("false|0|1");
        rest.SetResult();

        await Assert.That(await page.Until(shown, expected)).IsEqualTo(expected);
        await Task.Delay(300);
        await Assert.That(await page.Text(shown)).IsEqualTo(expected);
    }

    [Test]
    [Arguments(false, "/file")]
    [Arguments(true, "/")]
    public async Task ALinkOfTheBrowsers_IsFollowedWhenTheBeforeHasPassed_AndNotWhenItFails(bool refuses, string expected)
    {
        var rest = new TaskCompletionSource();
        await using var site = new Site().Page("/", Body).Page("/file", "the file");
        await using var page = await Checked(site, "#out", refuses, rest.Task);

        await page.Press("#out");
        await site.Request(2);
        await Task.Delay(300);
        await Assert.That(await page.Text("return location.pathname")).IsEqualTo("/");
        rest.SetResult();

        await Assert.That(await page.Until("return location.pathname", expected)).IsEqualTo(expected);
        await Task.Delay(300);
        await Assert.That(await page.Until("return location.pathname", expected)).IsEqualTo(expected);
    }

    // the check took the form away: there is nothing left to do
    [Test]
    public async Task WhatIsGone_WhenTheBeforeHasPassed_DoesNothing()
    {
        await using var site = new Site().Page("/", Body).Page("/file", "the file");
        await using var page = await Checked(site, "#out", false, Task.CompletedTask);
        site.Answer("/check", await site.Element("remove", "#out"));

        await page.Press("#out");

        await Assert.That(await page.Until("return String(document.querySelector('#out'))", "null")).IsEqualTo("null");
        await Task.Delay(300);
        await Assert.That(await page.Text("return location.pathname")).IsEqualTo("/");
    }

    // a page's own code that clicks another element in the click takes nothing from the one it is in
    [Test]
    public async Task AClick_ThatClicksAnother_IsStillHeld()
    {
        await using var site = new Site().Page("/", Body);
        await using var page = await Checked(site, "#send", true, Task.CompletedTask);
        await page.Evaluate("document.querySelector('#send').addEventListener('click', () => document.querySelector('#box').click())");

        await page.Press("#send");
        await site.Request(2);
        await Task.Delay(400);

        await Assert.That(Paths(site)).IsEqualTo("/bind,/check");
    }

    [Test]
    public async Task AClickNothingWaitsFor_IsLeftToTheBrowser()
    {
        await using var site = new Site().Page("/", Body);
        await using var page = await Page.Open(site);
        await page.Evaluate("""
            window.seen = [];
            app.screen.element['#box'].on.click.before(() => undefined);
            window.addEventListener('click', event => seen.push(event.isTrusted + ':' + event.defaultPrevented));
            """);

        await page.Press("#box");
        await Task.Delay(200);

        await Assert.That(await page.Text("return seen.join() + '|' + document.querySelector('#box').checked")).IsEqualTo("true:false|true");
    }

    // the button is there though what the person hit in it is not; and the two are still one ask, so what the before showed stays
    [Test]
    public async Task ABeforeThatRedrawsTheButton_StillSends_AndKeepsWhatItShowed()
    {
        await using var site = new Site().Page("/", Body);
        site.Answer("/order", await site.Text("ordered"));
        site.Answer("/warn", await site.Error("late today"));
        await using var page = await Page.Open(site);
        await page.Evaluate("""
            app.screen.element['#send'].on.click.before(async () => {
                document.querySelector('#send').textContent = 'checking';
                await app.goal['/warn'].call();
            });
            """);

        await page.Press("#icon");

        await Assert.That(await page.Until(Ready, "ordered")).IsEqualTo("ordered");
        await Assert.That(await page.Text("return [...document.querySelectorAll('.plang-error')].map(e => e.textContent).join()"))
            .IsEqualTo("late today");
    }

    [Test]
    [Arguments("#send", "#icon", "/order")]
    [Arguments("#out", "#mark", "/file")]
    public async Task AServersBeforeThatRedrawsTheInside_StillLetsItThrough(string element, string hit, string expected)
    {
        await using var site = new Site().Page("/", Body).Page("/file", "the file");
        await using var page = await Checked(site, element, false, Task.CompletedTask);
        site.Answer("/check", await site.Element("replace", element, await site.Text("checking")));

        await page.Press(hit);

        if (expected == "/file") await Assert.That(await page.Until("return location.pathname", "/file")).IsEqualTo("/file");
        else await Assert.That((await site.Request(3)).Path).IsEqualTo(expected);
    }

    // what the page's own code said no to isn't done after all
    [Test]
    public async Task AClickThePageCancelled_IsNotDoneAfterABeforeThatWaited()
    {
        await using var site = new Site().Page("/", Body);
        await using var page = await Checked(site, "#send", false, Task.CompletedTask);
        await page.Evaluate("document.querySelector('#send').addEventListener('click', event => event.preventDefault())");

        await page.Press("#send");
        await site.Request(2);
        await Task.Delay(400);

        await Assert.That(Paths(site)).IsEqualTo("/bind,/check");
    }

    // disabled against a second click, it still sends the first
    [Test]
    public async Task ABeforeThatDisablesTheButton_StillSends()
    {
        await using var site = new Site().Page("/", Body);
        site.Answer("/order", await site.Text("ordered"));
        await using var page = await Page.Open(site);
        await page.Evaluate("""
            app.screen.element['#send'].on.click.before(async () => {
                document.querySelector('#send').disabled = true;
                await new Promise(done => setTimeout(done, 50));
            });
            """);

        await page.Press("#send");

        await Assert.That(await page.Until(Ready, "ordered")).IsEqualTo("ordered");
    }
}
