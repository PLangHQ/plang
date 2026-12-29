namespace PLang.Tests.App.Modules.option;

/// <summary>The default an empty option reads as, made from the catalog's property, is the one the action's class is born
/// with: the same type, kind and value, for every option that has one.</summary>
public class OptionDefaultTests : variable.NeverSetFixture
{
    [Test]
    public async Task EveryCatalogDefault_IsTheOneTheClassIsBornWith()
    {
        var different = new List<string>();
        var asked = 0;
        foreach (var module in App.module.list.Items())
            foreach (var name in module.ActionNames)
            {
                var action = module[name]!;
                var born = module.Create(name, Ctx);
                foreach (var property in action.Property.Where(property => property.HasDefault))
                {
                    if (property.Member is not System.Reflection.PropertyInfo member) continue;
                    asked++;
                    var held = await Written((global::app.data.@this)member.GetValue(born)!);
                    var made = await Written(new global::app.data.@this(property.Name, property.Type.Make(property.Default, Ctx), context: Ctx));
                    if (held != made) different.Add($"{module.Name}.{name} {property.Name}: {held} / {made}");
                }
            }

        await Assert.That(asked).IsGreaterThan(50);
        await Assert.That(string.Join("\n", different)).IsEqualTo("");

        // a name is what it names; any other is read as the slot reads it
        async Task<string> Written(global::app.data.@this data)
        {
            if (data.Peek() is global::app.type.item.variable.@this variable) return $"{variable.Type} {variable}";
            var value = await data.Value();
            var text = await global::app.View.Store.Text(new global::app.data.@this("", value, context: Ctx), Ctx);
            return $"{data.Error?.Message}{value?.GetType().FullName} {value?.Type} {text}";
        }
    }
}
