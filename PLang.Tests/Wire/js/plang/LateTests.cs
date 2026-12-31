namespace PLang.Tests.Js;

/// <summary>The rest of an answer that comes when another page is shown: it is about the page it was asked on, or the one it
/// brought, and touches no other.</summary>
[ParallelLimiter<Browsers>]
public class LateTests
{
    private const string Start = """
        <a id="a" href="/product/a">a</a><a id="b" href="/product/b">b</a>
        <a id="add" href="/add" plang-target="#price">add</a><a id="tab" href="/tab" plang-target="#none">tab</a>
        <p id="price">start</p><button id="buy" type="button">buy</button>
        """;

    private const string Shown = "return location.pathname + '|' + document.querySelector('#price')?.textContent";

    private static async Task<string> Product(Site site, string name)
        => await site.Html($"""<a id="b" href="/product/b">b</a><p id="price">{name}</p><button id="buy" type="button">buy</button>""");

    // a line that does nothing: what comes after it waits
    private static async Task<string> Nothing(Site site) => await site.Element("append", "body", await site.Text(""));

    private static async Task<int> Errors(Page page)
        => int.Parse(await page.Text("return String(document.querySelectorAll('.plang-error').length)"));

    // the page of a is shown when the person goes on to b, and then the rest of a comes: what it says of the price and of the button
    [Test]
    public async Task ThePageBefore_WritesAndBindsNothing_OnTheNext()
    {
        var rest = new TaskCompletionSource();
        await using var site = new Site().Page("/", Start);
        string[] lines = [await Product(site, "a"), await site.Element("replace", "#price", await site.Text("a costs 1")),
            await site.Event("#buy", "click", await site.Goal("/cart/add", "id", await site.Text("a"))),
            await site.Element("remove", "#nowhere")];
        site.Answer("/product/a", _ => new Reply(lines) { Rest = rest.Task });
        site.Answer("/product/b", await Product(site, "b"));
        await using var page = await Page.Open(site);

        await page.Click("#a");
        await Assert.That(await page.Until(Shown, "/product/a|a")).IsEqualTo("/product/a|a");
        await page.Click("#b");
        await Assert.That(await page.Until(Shown, "/product/b|b")).IsEqualTo("/product/b|b");
        rest.SetResult();
        await Task.Delay(400);
        await page.Click("#buy");
        await Task.Delay(300);

        await Assert.That(await page.Text(Shown)).IsEqualTo("/product/b|b");
        await Assert.That(string.Join(",", site.Requests.Select(r => r.Path))).IsEqualTo("/product/a,/product/b");
        await Assert.That(await Errors(page)).IsEqualTo(0);
    }

    // asked after the link to b, while that was still on its way: later than b, and still about the page before
    [Test]
    [Arguments("content")]
    [Arguments("element")]
    [Arguments("navigate")]
    [Arguments("step")]
    public async Task WhatWasAskedOnThePageBefore_AfterTheLinkToTheNext_TouchesNothingThere(string what)
    {
        var b = new TaskCompletionSource();
        var rest = new TaskCompletionSource();
        await using var site = new Site().Page("/", Start);
        var nothing = await Nothing(site);
        var product = await Product(site, "b");
        var line = what switch
        {
            "content" => await site.Text("added"),
            "element" => await site.Element("replace", "#price", await site.Text("added")),
            "navigate" => await site.Navigate("/cart"),
            _ => await site.Navigate(step: -1),
        };
        site.Answer("/product/b", _ => new Reply(nothing, product) { Rest = b.Task });
        site.Answer("/add", _ => new Reply(nothing, line) { Rest = rest.Task });
        await using var page = await Page.Open(site);

        await page.Click("#b");
        await site.Request();
        await page.Click("#add");
        await site.Request(2);
        b.SetResult();
        await Assert.That(await page.Until(Shown, "/product/b|b")).IsEqualTo("/product/b|b");
        rest.SetResult();
        await Task.Delay(400);

        await Assert.That(await page.Text(Shown)).IsEqualTo("/product/b|b");
        await Assert.That(await Errors(page)).IsEqualTo(0);
    }

    // an address that changes is no other page: what was asked on it still lands
    [Test]
    public async Task AWrite_StillLands_WhenOnlyTheAddressHasMoved()
    {
        var rest = new TaskCompletionSource();
        await using var site = new Site().Page("/", Start);
        var nothing = await Nothing(site);
        var added = await site.Element("replace", "#price", await site.Text("added"));
        site.Answer("/add", _ => new Reply(nothing, added) { Rest = rest.Task });
        site.Answer("/tab", await site.Navigate("/tab/2"));
        await using var page = await Page.Open(site);

        await page.Click("#add");
        await site.Request();
        await page.Click("#tab");
        await Assert.That(await page.Until("return location.pathname", "/tab/2")).IsEqualTo("/tab/2");
        rest.SetResult();

        await Assert.That(await page.Until(Shown, "/tab/2|added")).IsEqualTo("/tab/2|added");
    }

    // the page it brings is dropped, for the person went back since: what it says of that page goes with it, though the one it was
    // asked on still stands
    [Test]
    public async Task WhatComesAfterAPageThatWasDropped_WritesNothing()
    {
        var rest = new TaskCompletionSource();
        var back = new TaskCompletionSource();
        await using var site = new Site().Page("/", Start);
        var nothing = await Nothing(site);
        var product = await Product(site, "a");
        var price = await site.Element("replace", "#price", await site.Text("a costs 1"));
        site.Answer("/product/a", _ => new Reply(nothing, product, price) { Rest = rest.Task });
        site.Answer("/", _ => new Reply(nothing, nothing) { Rest = back.Task });
        site.Answer("/tab", await site.Navigate("/tab/2"));
        await using var page = await Page.Open(site);
        await page.Click("#tab");
        await Assert.That(await page.Until("return location.pathname", "/tab/2")).IsEqualTo("/tab/2");

        await page.Click("#a");
        await site.Request(2);
        await page.Evaluate("history.back()");
        await site.Request(3);
        rest.SetResult();
        await Task.Delay(400);

        await Assert.That(await page.Text(Shown)).IsEqualTo("/|start");
        back.SetResult();
    }

    // the person asked for it after b, so it takes b's place, at the address it says
    [Test]
    public async Task APageAskedForAfterTheNext_ComesInItsPlace_AtTheAddressItNavigatesTo()
    {
        var b = new TaskCompletionSource();
        var rest = new TaskCompletionSource();
        await using var site = new Site().Page("/", Start);
        var nothing = await Nothing(site);
        var product = await Product(site, "b");
        string[] lines = [nothing, await site.Navigate("/cart"), await Product(site, "cart")];
        site.Answer("/product/b", _ => new Reply(nothing, product) { Rest = b.Task });
        site.Answer("/product/a", _ => new Reply(lines) { Rest = rest.Task });
        await using var page = await Page.Open(site);

        await page.Click("#b");
        await site.Request();
        await page.Click("#a");
        await site.Request(2);
        b.SetResult();
        await Assert.That(await page.Until(Shown, "/product/b|b")).IsEqualTo("/product/b|b");
        rest.SetResult();

        await Assert.That(await page.Until(Shown, "/cart|cart")).IsEqualTo("/cart|cart");
    }
}
