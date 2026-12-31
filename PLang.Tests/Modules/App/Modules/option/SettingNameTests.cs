namespace PLang.Tests.App.Modules.option;

/// <summary>
/// An option a step leaves out is answered by the module's setting of its name. So over the whole catalog, a module's
/// setting has no member with the name of one of its actions' options unless it is of the option's type: else the saved
/// setting breaks the action.
/// </summary>
public class SettingNameTests
{
    [Test]
    public async Task NoModuleSettingHasAMemberNamedForAnOptionOfAnotherType()
    {
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        var settings = typeof(global::app.@this).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(global::app.type.item.setting.module.@this)))
            .ToList();
        var shared = new List<string>();
        var other = new List<string>();

        foreach (var module in app.module.list.Items())
        {
            var setting = settings.FirstOrDefault(type => type.Namespace == $"app.module.{module.Name}.setting");
            if (setting == null) continue;
            foreach (var name in module.ActionNames.ToList())
                foreach (var option in module[name]!.Property)
                {
                    var member = setting.GetProperty(option.Name, System.Reflection.BindingFlags.Public
                        | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.IgnoreCase
                        | System.Reflection.BindingFlags.DeclaredOnly);
                    if (member?.SetMethod == null) continue;
                    var where = $"{module.Name}.{name}.{option.Name}";
                    shared.Add(where);
                    if (app.type.list[member.PropertyType].ClrType != option.Type.ClrType)
                        other.Add($"{where}: the setting's is a {app.type.list[member.PropertyType].Name}, the option a {option.Type.Name}");
                }
        }

        // the walk sees them: this one is of the option's own type
        await Assert.That(shared).IsNotEmpty();
        await Assert.That(other).IsEmpty();
    }
}
