using sensitive = global::app.type.item.sensitive.@this;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>A liquid template shows a secret as ****, and what it answers is then a secret too: shown it is the page,
/// used it stops. A filter, a condition or an index that takes a secret's text is a use, and stops the render.</summary>
public class SensitiveTemplateTests : SensitiveFixture
{
    private async Task<global::app.data.@this> Render(string template)
    {
        await Secret("password");
        await Run("variable.set(Name=%form%, Value={\"name\": \"Jon\", \"p\": %password%})");
        await Ctx.Variable.Set("template", template);
        return await Run("ui.render(Template=%template%, IsFile=false)", "variable.set(Name=%page%, Value=%!data%)");
    }

    [Test]
    [Arguments("Hi {{ password }}!", "Hi ****!")]
    [Arguments("{{ form.name }}: {{ form.p }}", "Jon: ****")]
    [Arguments("{{ form }}", "{\"name\":\"Jon\",\"p\":\"****\"}")]
    [Arguments("{% capture x %}{{ password }}{% endcapture %}[{{ x }}]", "[****]")]
    public async Task ATemplateShowingASecret_IsASecretItself(string template, string page)
    {
        Listen();
        var result = await Render(template);
        await Assert.That(result.Success).IsTrue().Because(Why(result));

        await Run("output.write(Data=%page%)");
        await Assert.That(Output).Contains(page);
        await Assert.That(Output).DoesNotContain(Password);
        await Assert.That(await (await Ctx.Variable.Get("page")).Value()).IsTypeOf<sensitive>();
        await StopsKeeping(await Run("crypto.hash(Data=%page%)"));
        await StopsKeeping(await Run("condition.if(Left=%page%, Operator=\"==\", Right=\"a\") { variable.set(Name=%ran%, Value=true) }"));
    }

    // what is captured is only what it shows; hashed, two secrets would be one, and the page wouldn't hold the mask
    [Test]
    public async Task ACapturedSecret_ThenHashed_CantBeUsed()
    {
        var result = await Render("{% capture x %}{{ password }}{% endcapture %}{{ x | sha256 }}");

        if (result.Success) await StopsKeeping(await Run("crypto.hash(Data=%page%)"));
        else await Keeps(result);
    }

    [Test]
    [Arguments("{{ password | sha256 }}")]
    [Arguments("{{ password | append: 'x' }}")]
    [Arguments("{{ 'x' | append: password }}")]
    [Arguments("{{ password | base64_encode }}")]
    [Arguments("{{ password | json }}")]
    [Arguments("{{ password | text }}")]
    [Arguments("{{ password | raw }}")]
    [Arguments("{{ form | json }}")]
    [Arguments("{{ form[password] }}")]
    public async Task ATemplateUsingASecret_Stops(string template)
    {
        var result = await Render(template);

        await StopsKeeping(result);
        await Assert.That(await IsSet("page")).IsFalse();
    }

    // the one who wants it shown is told how
    [Test]
    [Arguments("{{ form | json }}")]
    [Arguments("{{ form | text }}")]
    [Arguments("{{ form | raw }}")]
    [Arguments("{{ password | sha256 }}")]
    public async Task AFilterStoppedByASecret_SaysHowItIsShown(string template)
    {
        var result = await Render(template);

        await StopsKeeping(result);
        await Assert.That(result.Error!.Key).IsEqualTo("SecretInside");
        await Assert.That(result.Error.Message).Contains("{{ form }}");
    }

    // liquid asks these of what a value is to it, never of a plang value's text: they tell nothing of a secret, not even
    // that it shows as ****
    [Test]
    [Arguments("{{ password | size }}")]
    [Arguments("{% if password contains '*' %}yes{% endif %}")]
    [Arguments("{% if form.p contains '*' %}yes{% endif %}")]
    [Arguments("{% if password == '****' %}yes{% endif %}")]
    public async Task ATemplateAskingAboutASecret_IsToldNothing(string template)
    {
        var result = await Render(template);

        await Keeps(result);
        if (result.Success) await Assert.That(await Held("page")).IsNotEqualTo("yes").And.IsNotEqualTo("4");
    }

    // a condition asks whether it is there: a question a secret answers
    [Test]
    public async Task ATemplateAskingWhetherItIsThere_IsAPlainText()
    {
        var result = await Render("{% if password %}has one{% endif %}");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await (await Ctx.Variable.Get("page")).Value()).IsTypeOf<global::app.type.item.text.@this>();
        await Assert.That(await Held("page")).IsEqualTo("has one");
    }

    // a json template's answer is data, which has no way to say it holds a secret
    [Test]
    public async Task AJsonTemplate_WithASecretWrittenIntoIt_Stops()
    {
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(Dir, "a.json"), "{\"p\": \"{{ password }}\"}");
        await Secret("password");

        var result = await Run("ui.render(Template=\"a.json\")", "variable.set(Name=%page%, Value=%!data%)");

        await StopsKeeping(result);
        await Assert.That(await IsSet("page")).IsFalse();
    }

    [Test]
    [Arguments("{{ form.name }} {{ 1.2345 }} {{ form.name | append: '!' }} {{ form | text }} {{ form.name | raw }}", "Jon 1.2345 Jon! {\"name\":\"Jon\"} Jon")]
    [Arguments("{% for c in list %}{{ c }};{% endfor %}{{ list | join: '-' }}", "1;2;1-2")]
    public async Task ATemplateWithoutASecret_IsAsItWas(string template, string page)
    {
        await Run("variable.set(Name=%form%, Value={\"name\": \"Jon\"})", "variable.set(Name=%list%, Value=[1, 2])");
        await Ctx.Variable.Set("template", template);

        var result = await Run("ui.render(Template=%template%, IsFile=false)", "variable.set(Name=%page%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("page")).IsEqualTo(page);
        await Assert.That(await (await Ctx.Variable.Get("page")).Value()).IsTypeOf<global::app.type.item.text.@this>();
    }
}
