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

    private const string Image = """<input id="delete" type="image" name="act" value="delete" width="40" height="20">""";

    // which button it was is said though a before disabled it against a second click; a field that is disabled is not sent
    [Test]
    [Arguments("click", "post", "")]
    [Arguments("click", "get", "")]
    [Arguments("submit", "post", "")]
    [Arguments("submit", "get", "")]
    [Arguments("click", "post", "external")]
    [Arguments("click", "get", "", """<input id="delete" type="submit" name="act" value="delete">""")]
    [Arguments("click", "post", "", Image)]
    [Arguments("click", "get", "", Image)]
    [Arguments("none", "post", "", Image)]
    [Arguments("none", "get", "", Image)]
    public async Task AButtonABeforeDisabled_IsSentWithItsName(string moment, string method, string rel,
        string button = """<button id="delete" name="act" value="delete">delete</button>""")
    {
        await using var site = new Site().Page("/", $"""
            <form id="f" action="/order" method="{method}" rel="{rel}" plang-target="#ready"><input name="off" value="off" disabled>
            <button name="act" value="save">save</button>{button}</form><p id="ready"></p>
            """);
        site.Answer("/order", await site.Text("ordered"));
        await using var page = await Page.Open(site);
        if (moment != "none") await page.Evaluate("""
            app.screen.element[a0 === 'click' ? '#delete' : '#f'].on[a0].before(async () => {
                document.querySelector('#delete').disabled = true;
                await new Promise(done => setTimeout(done, 50));
            });
            """, moment);

        await page.Press("#delete");

        var request = await site.Request();
        if (rel == "external") await Assert.That(request.Body).IsEqualTo("act=delete");
        else if (method == "get") await Assert.That(request.Url.Query).IsEqualTo("?act=delete");
        else
        {
            await Assert.That(request.Entry("act")).IsEqualTo("text|delete");
            await Assert.That(request.Body).DoesNotContain("off");
        }
        if (rel == "" && moment != "none") await Assert.That(await page.Text("return String(document.querySelector('#delete').disabled)")).IsEqualTo("true");
    }

    // each is done once, on what the browser acts on, though the before took away what was hit in it
    [Test]
    [Arguments("""<label id="on"><i id="in"><b id="hit">on</b></i><input id="it" type="checkbox"></label>""", "checked")]
    [Arguments("""<details id="it"><summary id="on"><i id="in"><b id="hit">more</b></i></summary>text</details>""", "open")]
    public async Task ALabelAndASummary_WorkThoughTheirInsideWasTaken(string html, string state)
    {
        await using var site = new Site().Page("/", Body + html);
        await using var page = await Checked(site, "#on", false, Task.CompletedTask);
        site.Answer("/check", await site.Element("replace", "#in", await site.Text("checking")));

        await page.Press("#hit");

        await Assert.That(await page.Until($"return String(document.querySelector('#it').{state})", "true")).IsEqualTo("true");
    }

    // a control in a label is clicked itself: done again on the label, the browser would click the control once more, and ask again
    [Test]
    [Arguments("""<input id="hit" type="submit" form="f">""", "/bind,/check,/order")]
    [Arguments("""<textarea id="hit"></textarea>""", "/bind,/check")]
    [Arguments("""<select id="hit" size="2"><option>one</option></select>""", "/bind,/check")]
    [Arguments("""<progress id="hit"></progress>""", "/bind,/check")]
    [Arguments("""<input type="checkbox"><input id="hit">""", "/bind,/check")]
    [Arguments("""<input type="checkbox"><textarea id="hit"></textarea>""", "/bind,/check")]
    [Arguments("""<input type="checkbox"><select id="hit" size="2"><option>one</option></select>""", "/bind,/check")]
    public async Task AControlInALabel_AsksOnce(string control, string expected)
    {
        await using var site = new Site().Page("/", Body + $"""<label id="on">{control}</label>""");
        await using var page = await Checked(site, "#on", false, Task.CompletedTask);

        await page.Press("#hit");
        await site.Request(2);
        await Task.Delay(500);

        await Assert.That(Paths(site)).IsEqualTo(expected);
    }

    // the page's own code disables it when the form is submitted, and it stays so
    [Test]
    public async Task AButtonDisabledAtTheSubmit_StaysDisabled()
    {
        await using var site = new Site().Page("/", Body);
        await using var page = await Checked(site, "#send", false, Task.CompletedTask);
        await page.Evaluate("document.addEventListener('submit', () => { document.querySelector('#send').disabled = true; })");

        await page.Press("#send");
        await Assert.That(await page.Until(Ready, "ordered")).IsEqualTo("ordered");

        await Assert.That(await page.Text("return String(document.querySelector('#send').disabled)")).IsEqualTo("true");
    }

    // the page's own code enables it again for another try, and it stays so
    [Test]
    [Arguments("", "")]
    [Arguments("external", "")]
    [Arguments("", "required")]
    public async Task AButtonThePageEnabledAgain_StaysEnabled(string rel, string required)
    {
        await using var site = new Site().Page("/", $"""
            <form id="f" action="/order" method="post" rel="{rel}"><input {required}><button id="send" name="act" value="send">send</button></form>
            """);
        await using var page = await Page.Open(site);
        await page.Evaluate("""
            window.seen = 0;
            const button = document.querySelector('#send');
            app.screen.element['#send'].on.click.before(async () => {
                button.disabled = true;
                await new Promise(done => setTimeout(done, 50));
            });
            for (const name of ['submit', 'invalid'])
                document.querySelector('#f').addEventListener(name, event => { event.preventDefault(); button.disabled = false; seen++; }, true);
            """);

        await page.Press("#send");
        await Assert.That(await page.Until("return String(seen)", "1")).IsEqualTo("1");

        await Assert.That(await page.Text("return String(document.querySelector('#send').disabled)")).IsEqualTo("false");
    }

    // the browser takes an enabled one itself: it is there once
    [Test]
    public async Task AButtonThePageEnabledAtTheSubmit_IsSentOnce()
    {
        await using var site = new Site().Page("/", """
            <form id="f" action="/order" method="post" rel="external"><button id="send" name="act" value="send">send</button></form>
            """);
        site.Answer("/order", await site.Text("ordered"));
        await using var page = await Page.Open(site);
        await page.Evaluate("""
            const button = document.querySelector('#send');
            app.screen.element['#send'].on.click.before(async () => {
                button.disabled = true;
                await new Promise(done => setTimeout(done, 50));
            });
            document.querySelector('#f').addEventListener('submit', () => { button.disabled = false; });
            """);

        await page.Press("#send");

        await Assert.That((await site.Request()).Body).IsEqualTo("act=send");
    }

    // the page stopped the first and lets the second through: the button is said once
    [Test]
    public async Task ASecondTry_AfterOneThePageStopped_IsSentOnce()
    {
        await using var site = new Site().Page("/", """
            <form id="f" action="/order" method="post" rel="external"><button id="send" name="act" value="send">send</button></form>
            """);
        site.Answer("/order", await site.Text("ordered"));
        await using var page = await Page.Open(site);
        await page.Evaluate("""
            window.seen = 0;
            const button = document.querySelector('#send');
            app.screen.element['#send'].on.click.before(async () => {
                button.disabled = true;
                await new Promise(done => setTimeout(done, 50));
            });
            document.querySelector('#f').addEventListener('submit', event => {
                if (seen++ === 0) { event.preventDefault(); button.disabled = false; }
            });
            """);

        await page.Press("#send");
        await Assert.That(await page.Until("return String(seen)", "1")).IsEqualTo("1");
        await page.Press("#send");

        await Assert.That((await site.Request()).Body).IsEqualTo("act=send");
    }

    // a button with no name is not said, as in the browser
    [Test]
    public async Task AButtonWithNoName_IsNotSent()
    {
        await using var site = new Site().Page("/", """
            <form id="f" action="/order" method="get"><input name="x" value="1"><button id="send" value="send">send</button></form>
            """);
        site.Answer("/order", await site.Text("ordered"));
        await using var page = await Page.Open(site);

        await page.Press("#send");

        await Assert.That((await site.Request()).Url.Query).IsEqualTo("?x=1");
    }
}
