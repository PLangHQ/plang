using Dict = global::app.type.item.dict.@this;
using Rows = global::app.type.item.list.@this;

namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 3, row 11 (43, point 2): a change nobody checked never keeps the schema. The values' own change
/// members, called with no step, as a module's code would.</summary>
public class SchemaChangeMemberTests : SchemaFixture
{
    private async Task<T> Held<T>(string name) => (T)(object)(await (await Ctx.Variable.Get(name)).Value())!;

    private async Task<string> TypeOf(global::app.type.item.@this value)
    {
        await Ctx.Variable.Set("changed", value);
        return await Type("changed");
    }

    [Test]
    public async Task S311_ADictOfASchema_WithAKeySet_HasNone()
    {
        await Made($"{{{Sent}}}");
        var form = await Held<Dict>("form");

        var changed = form.Set("age", "not a number");

        await Assert.That(await TypeOf(changed)).IsEqualTo("dict");
        await Assert.That(await Type("form")).IsEqualTo("createUser");
    }

    [Test] // a schema with no fields of its own, only a part's: the key is that part's to ask about
    public async Task S311_ADictOfOneThatOnlyAPartHasFieldsOf_WithAKeySet_HasNone()
    {
        File("part.schema.json", """
            { "type": "object", "if": { "properties": { "k": { "const": "1" } }, "required": ["k"] },
              "then": { "properties": { "a": { "type": "integer" } } } }
            """);
        await Made("{k: \"2\"}", "part.schema.json");
        var form = await Held<Dict>("form");

        var changed = await (await form.Set("a", false, "x", Ctx)).Value();

        await Assert.That(await TypeOf(changed!)).IsEqualTo("dict");
        await Assert.That(await Type("form")).IsEqualTo("part");
    }

    [Test]
    [Arguments("add")]
    [Arguments("set")]
    [Arguments("remove")]
    public async Task S311_AListOfASchema_ChangedByItsOwnMember_HasNone(string change)
    {
        await Made("[{id: 1}, {id: 2}]", Orders);
        var rows = await Held<Rows>("form");
        var held = await Type("form");

        var changed = change switch
        {
            "add" => rows.Add(Ctx.Ok("not an order")),
            "set" => rows.SetAt(0, Ctx.Ok("not an order")),
            _ => rows.RemoveAt(0),
        };

        await Assert.That(held).IsEqualTo("list<order>");
        await Assert.That(await TypeOf(changed)).IsEqualTo("list");
        await Assert.That(await Type("form")).IsEqualTo("list<order>");
    }

    [Test] // turned round, no rule can break: the one change that keeps the schema (95)
    public async Task S311_AListTurnedRound_KeepsItsType()
    {
        await Made("[{id: 1}, {id: 2}]", Orders);
        var rows = await Held<Rows>("form");

        await Assert.That(await TypeOf(rows.Reverse())).IsEqualTo("list<order>");
    }
}
