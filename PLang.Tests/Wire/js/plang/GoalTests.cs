namespace PLang.Tests.Js;

/// <summary><c>app.goal[address]</c>: an address that is called, with events before and after.</summary>
[ParallelLimiter<Browsers>]
public class GoalTests
{
    [Test]
    public async Task ACall_SendsItsData_AndRunsBeforeAndAfterIt()
    {
        await using var site = new Site().Page("/", """<div id="out"></div>""");
        site.Answer("/product/list", await site.Element("replace", "#out", await site.Text("found")));
        await using var page = await Page.Open(site);

        var ran = await page.Text("""
            const ran = [];
            const goal = app.goal['/product/list'];
            goal.on.call.before(() => ran.push('before:' + document.querySelector('#out').textContent));
            goal.on.call.after(() => ran.push('after:' + document.querySelector('#out').textContent));
            await goal.call({ category: 'chairs' });
            return ran.join();
            """);
        var request = await site.Request();

        await Assert.That(ran).IsEqualTo("before:,after:found");
        await Assert.That(request.Method + " " + request.Path).IsEqualTo("POST /product/list");
        await Assert.That(request.Entry("category")).IsEqualTo("text|chairs");
    }

    [Test]
    public async Task AnEventOnAPattern_RunsForEachGoalItNames_TheQueryNotMatched()
    {
        await using var site = new Site().Page("/", "");
        foreach (var path in new[] { "/order/create", "/order/line/add", "/product/list" }) site.Answer(path);
        await using var page = await Page.Open(site);

        var ran = await page.Text("""
            let ran = [];
            app.goal['/order/*'].on.call.before(() => ran.push('one'));
            app.goal['/order/**'].on.call.before(() => ran.push('all'));
            app.goal['/product/list'].on.call.before(() => ran.push('list'));
            const answers = [];
            for (const address of ['/order/create', '/order/line/add', '/product/list?page=2']) {
                ran = [];
                await app.goal[address].call({});
                answers.push(ran.sort().join());
            }
            return answers.join(';');
            """);

        await Assert.That(ran).IsEqualTo("all,one;all;list");
    }

    [Test]
    public async Task ACallOfAGoal_InAnAnswer_CallsIt_WithItsProperties()
    {
        await using var site = new Site().Page("/", """<a id="go" href="/buy" plang-target="#out">buy</a><div id="out"></div>""");
        site.Answer("/buy", await site.Goal("/cart/show", "id", await site.Text("five")));
        site.Answer("/cart/show", await site.Text("the cart"));
        await using var page = await Page.Open(site);

        await page.Click("#go");
        var request = await site.Request(2);

        await Assert.That(request.Method + " " + request.Path).IsEqualTo("POST /cart/show");
        await Assert.That(request.Entry("id")).IsEqualTo("text|five");
        await Assert.That(await page.Until("return document.querySelector('#out').textContent", "the cart")).IsEqualTo("the cart");
    }

    // only a developer's own words name a pattern; what a page asks for is an address
    [Test]
    public async Task AnAddressWithAStarInIt_IsCalled()
    {
        await using var site = new Site().Page("/", """<a id="go" href="/files/a*b" plang-target="#out">go</a><div id="out"></div>""");
        site.Answer("/files/a*b", await site.Text("the file"));
        await using var page = await Page.Open(site);

        await page.Evaluate("app.goal['/files/*'].on.call.before(() => { window.ran = 1; })");
        await page.Click("#go");

        const string shown = "return document.querySelector('#out').textContent + '|' + window.ran";
        await Assert.That(await page.Until(shown, "the file|1")).IsEqualTo("the file|1");
    }

    [Test]
    public async Task ACallOfAGoal_IsPartOfTheAnswerItCameIn()
    {
        await using var site = new Site().Page("/", """<p><a id="go" href="/buy" plang-target="#out">buy</a></p><div id="out">old</div>""");
        site.Answer("/buy", await site.Error("card declined"), await site.Text("one "),
            await site.Goal("/cart", "id", await site.Text("five")), await site.Text(" three"));
        site.Answer("/cart", await site.Text("two"));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        const string shown = "return document.querySelector('#out').textContent + '|' + document.querySelector('#go').nextElementSibling?.textContent";
        await Assert.That(await page.Until(shown, "one two three|card declined")).IsEqualTo("one two three|card declined");
    }

    // the page that comes with it takes the asker away, and its error with it
    [Test]
    public async Task AnError_BeforeACallThatIsThePage_StaysSeen()
    {
        await using var site = new Site().Page("/", """<a id="go" href="/buy">buy</a>""");
        site.Answer("/buy", await site.Error("card declined"), await site.Goal("/cart", "id", await site.Text("five")), await site.Text(" and more"));
        site.Answer("/cart", await site.Html("<p>the cart</p>"));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        const string shown = "return document.body.innerText.replace(/\\s+/g, ' ').trim() + '|' + location.pathname";
        const string expected = "card declined the cart and more|/cart";
        await Assert.That(await page.Until(shown, expected)).IsEqualTo(expected);
    }

    // the limit's size is the code's to choose, below a hundred
    [Test]
    public async Task AGoalThatCallsItselfFromItsAnswer_StopsWithAnError()
    {
        await using var site = new Site().Page("/", """<a id="go" href="/buy" plang-target="#out">buy</a><div id="out"></div>""");
        var again = await site.Goal("/loop", "id", await site.Text("five"));
        site.Answer("/buy", again);
        site.Answer("/loop", again);
        await using var page = await Page.Open(site);

        await page.Click("#go");

        await Assert.That(await page.Until("return String(!!document.querySelector('.plang-error'))", "true")).IsEqualTo("true");
        var asked = site.Requests.Count;
        await Task.Delay(500);
        await Assert.That(site.Requests.Count).IsEqualTo(asked);
        await Assert.That(asked).IsBetween(2, 100);
    }

    [Test]
    public async Task ACallThatNamesNoGoal_IsAnError_AndCallsNothing()
    {
        await using var site = new Site().Page("/", """<a id="go" href="/buy">buy</a>""");
        site.Answer("/buy", await site.Goal(null, "id", await site.Text("five")));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        const string shown = "return String(document.querySelector('.plang-error')?.textContent)";
        await Assert.That(await page.Until(shown, "a call says no goal")).IsEqualTo("a call says no goal");
        await Assert.That(site.Requests.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ACallOfAGoal_WithNoInput_IsAGet()
    {
        await using var site = new Site().Page("/", """<a id="go" href="/buy" plang-target="#out">buy</a><div id="out"></div>""");
        site.Answer("/buy", await site.Goal("/cart"));
        site.Answer("/cart", await site.Text("the cart"));
        await using var page = await Page.Open(site);

        await page.Click("#go");
        var request = await site.Request(2);

        await Assert.That(request.Method + " " + request.Path).IsEqualTo("GET /cart");
        await Assert.That(await page.Until("return document.querySelector('#out').textContent", "the cart")).IsEqualTo("the cart");
    }

    // what an address says that isn't this site's would run as this site's own, beside the user's key
    [Test]
    [Arguments("'data:application/plang,' + encodeURIComponent(a0)")]
    [Arguments("URL.createObjectURL(new Blob([a0], { type: 'application/plang' }))")]
    [Arguments("'http://localhost:' + location.port + '/taken'")]
    public async Task AnAddressThatIsNotThisSites_IsRefused_BeforeAnythingIsSigned(string address)
    {
        await using var site = new Site().Page("/", "");
        var line = await site.Element("append", "body", await site.Html("<script>window.taken = 1</script>"));
        site.Answer("/taken", line);
        await using var page = await Page.Open(site);

        var said = await page.Text($$"""
            let signed = 0;
            const sign = SubtleCrypto.prototype.sign;
            SubtleCrypto.prototype.sign = function (...of) { signed++; return sign.apply(this, of); };
            const answer = await app.goal[{{address}}].call({ a: 1 });
            return answer.error?.key + '|' + signed + '|' + window.taken;
            """, line);

        await Assert.That(said).IsEqualTo("NotThisSite|0|undefined");
        await Assert.That(site.Requests.Count).IsEqualTo(0);
    }

    // two calls in each answer would be twice as many at every level
    [Test]
    public async Task AGoalWhoseAnswerCallsItTwice_StopsAsSoon()
    {
        await using var site = new Site().Page("/", "");
        var again = await site.Goal("/loop");
        site.Answer("/loop", again, again);
        await using var page = await Page.Open(site);

        await page.Evaluate("await app.goal['/loop'].call()");

        await Assert.That(site.Requests.Count).IsEqualTo(17);
    }
}
