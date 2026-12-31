namespace PLang.Tests.Js;

/// <summary><c>app.goal[address]</c>: an address that is called, with events before and after.</summary>
[ParallelLimiter<Browsers>]
public class GoalTests
{
    [Test]
    public async Task ACall_SendsItsData_AndRunsBeforeAndAfterIt()
    {
        await using var site = new Site().Page("/", """<div id="out"></div>""");
        site.Answer("/product/list", await site.Call("replace", "#out", await site.Text("found")));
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
}
