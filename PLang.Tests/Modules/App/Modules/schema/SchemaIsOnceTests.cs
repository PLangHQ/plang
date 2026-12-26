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

    /// <summary>One with fields, and no <c>phone</c> among them.</summary>
    [global::app.LlmBuilder]
    public global::app.data.@this First(global::app.actor.context.@this context)
    {
        Calls++;
        return context.Ok(new Dictionary<string, object?> { ["a"] = 1 });
    }
}

/// <summary>test.md row 27a (79): a misspelt field stops the step, whatever is asked of it.</summary>
public class SchemaMisspeltTests : SchemaFixture
{
    [Test]
    [Arguments("is", "\"dict\"")]
    [Arguments("is", "\"text\"")]
    [Arguments("is", "\"createUser\"")]
    [Arguments("is", "\"createUser.schema.json\"")]
    [Arguments("isnot", "\"createUser\"")]
    [Arguments("isnot", "\"createUser.schema.json\"")]
    [Arguments("isnot", "\"dict\"")]
    [Arguments("==", "\"a\"")]
    [Arguments("!=", "\"a\"")]
    [Arguments(">", "1")]
    [Arguments("<", "1")]
    [Arguments(">=", "1")]
    [Arguments("<=", "1")]
    [Arguments("contains", "\"a\"")]
    [Arguments("notcontains", "\"a\"")]
    [Arguments("startswith", "\"a\"")]
    [Arguments("notstartswith", "\"a\"")]
    [Arguments("endswith", "\"a\"")]
    [Arguments("notendswith", "\"a\"")]
    [Arguments("in", "[\"a\"]")]
    [Arguments("notin", "[\"a\"]")]
    [Arguments("isempty", "null")]
    [Arguments("isnotempty", "null")]
    [Arguments("and", "true")]
    [Arguments("or", "true")]
    public async Task S27a_AMisspeltFieldOnTheLeft_Stops(string op, string right)
    {
        await Made($"{{{Sent}}}");

        await Stops([$"condition.if(Left=%form.phnoe%, Operator=\"{op}\", Right={right}) {{ variable.set(Name=%x%, Value=1) }}"],
            "phnoe");
    }

    [Test]
    public async Task S27a_AMisspeltFieldOnTheRight_Stops()
    {
        await Made($"{{{Sent}}}");

        await Stops(["condition.if(Left=\"a\", Operator=\"==\", Right=%form.phnoe%) { variable.set(Name=%x%, Value=1) }"],
            "phnoe");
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
