namespace PLang.Tests.Js;

/// <summary>An <c>element</c> the server sends: a verb asked of one element or many. The verbs that write are in
/// <see cref="ShowTests"/>.</summary>
[ParallelLimiter<Browsers>]
public class ElementTests
{
    private const string Go = """<a id="go" href="/do" plang-target="#none">go</a>""";

    private static async Task Ask(Site site, string verb, string selector, Func<Page, Task> then)
    {
        site.Answer("/do", await site.Element(verb, selector));
        await using var page = await Page.Open(site);
        await page.Click("#go");
        await then(page);
    }

    // one hidden by the attribute, one by its own style: both are seen after
    [Test]
    [Arguments("#a", "true|false")]
    [Arguments(".t", "true|true")]
    public async Task Show_MakesEachSeen(string selector, string expected)
    {
        await using var site = new Site().Page("/", Go + """<p class="t" id="a" hidden>1</p><p class="t" style="display:none">2</p>""");

        await Ask(site, "show", selector, async page => await Assert.That(await page.Until(
            "return [...document.querySelectorAll('.t')].map(e => e.checkVisibility()).join('|')", expected)).IsEqualTo(expected));
    }

    [Test]
    [Arguments("#a", "false|true")]
    [Arguments(".t", "false|false")]
    public async Task Hide_HidesEach(string selector, string expected)
    {
        await using var site = new Site().Page("/", Go + """<p class="t" id="a">1</p><p class="t">2</p>""");

        await Ask(site, "hide", selector, async page => await Assert.That(await page.Until(
            "return [...document.querySelectorAll('.t')].map(e => e.checkVisibility()).join('|')", expected)).IsEqualTo(expected));
    }

    [Test]
    [Arguments("#a", "1")]
    [Arguments(".t", "0")]
    public async Task Remove_TakesEachAway(string selector, string expected)
    {
        await using var site = new Site().Page("/", Go + """<p class="t" id="a">1</p><p class="t">2</p>""");

        await Ask(site, "remove", selector, async page => await Assert.That(await page.Until(
            "return String(document.querySelectorAll('.t').length)", expected)).IsEqualTo(expected));
    }

    // of many, which one has the focus isn't said: one of them has it
    [Test]
    [Arguments("#a")]
    [Arguments(".t")]
    public async Task Focus_GivesTheElementTheFocus(string selector)
    {
        await using var site = new Site().Page("/", Go + """<input><input class="t" id="a"><input class="t">""");

        await Ask(site, "focus", selector, async page => await Assert.That(await page.Until(
            "return String(document.activeElement.classList.contains('t'))", "true")).IsEqualTo("true"));
    }

    [Test]
    [Arguments("#a")]
    [Arguments(".t")]
    public async Task Scroll_BringsTheElementIntoView(string selector)
    {
        await using var site = new Site().Page("/", Go
            + """<div style="height:5000px"></div><p class="t" id="a">1</p><p class="t">2</p><div style="height:5000px"></div>""");

        await Ask(site, "scroll", selector, async page => await Assert.That(await page.Until("""
            return String([...document.querySelectorAll('.t')].some(e => {
                const { top, bottom } = e.getBoundingClientRect();
                return bottom > 0 && top < innerHeight;
            }));
            """, "true")).IsEqualTo("true"));
    }

    // what 2a sent as a call of an element is an element now: a call says a goal
    [Test]
    public async Task ACall_WhoseValueNamesAnElement_IsAnError_AndWritesNothing()
    {
        await using var site = new Site().Page("/", """<a id="go" href="/do">go</a><div id="out">old</div>""");
        site.Answer("/do", await site.CallOfAnElement("replace", "#out", await site.Text("new")));
        await using var page = await Page.Open(site);

        await page.Click("#go");

        const string shown = "return String(!!document.querySelector('.plang-error')) + '|' + document.querySelector('#out').textContent";
        await Assert.That(await page.Until(shown, "true|old")).IsEqualTo("true|old");
    }

    // a spinner is flex by the page's own style, which shows an element for all its `hidden`
    [Test]
    public async Task Hide_HidesWhatThePagesStyleShows_AndShowBringsItBackAsItWas()
    {
        await using var site = new Site().Page("/", """
            <a id="hide" href="/hide" plang-target="#none">hide</a><a id="show" href="/show" plang-target="#none">show</a>
            <p id="a" style="display:flex">1</p>
            """);
        site.Answer("/hide", await site.Element("hide", "#a"));
        site.Answer("/show", await site.Element("show", "#a"));
        await using var page = await Page.Open(site);
        const string seen = "return getComputedStyle(document.querySelector('#a')).display";

        await page.Click("#hide");
        await Assert.That(await page.Until(seen, "none")).IsEqualTo("none");
        await page.Click("#show");
        await Assert.That(await page.Until(seen, "flex")).IsEqualTo("flex");
    }
}
