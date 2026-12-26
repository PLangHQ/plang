namespace PLang.Tests.App.Modules.schema;

/// <summary>A value whose method counts its calls, and answers a text.</summary>
[global::app.Attributes.PlangType("counting-fixture")]
public sealed class CountingItem : global::app.type.item.@this
{
    public CountingItem(global::app.type.@this type) : base(type) { }

    public int Calls { get; private set; }

    [global::app.LlmBuilder]
    public global::app.data.@this Next(global::app.actor.context.@this context)
    {
        Calls++;
        return context.Ok("abc");
    }
}

/// <summary>test.md row 45ag (74): what <c>is</c> asks of is read once, whatever the word names.</summary>
public class SchemaIsOnceTests : SchemaFixture
{
    [Test]
    [Arguments("text", true)]                     // a type it is
    [Arguments("number", false)]                  // a type it isn't
    [Arguments("md", false)]                      // a kind
    [Arguments("createUser", false)]              // a schema's name
    [Arguments("createUser.schema.json", false)]  // a schema's file
    public async Task S45ag_AMethodOnTheLeftOfIs_IsCalledOnce(string word, bool answer)
    {
        var item = new CountingItem(App.type.list["item"]);
        await Ctx.Variable.Set("probe", item);

        await Succeeds("variable.set(Name=%is%, Value=false)",
            $"condition.if(Left=%probe.next()%, Operator=\"is\", Right=\"{word}\") {{ variable.set(Name=%is%, Value=true) }}");

        await Assert.That(item.Calls).IsEqualTo(1);
        await Assert.That(await Text("is")).IsEqualTo(answer ? "true" : "false");
    }
}
