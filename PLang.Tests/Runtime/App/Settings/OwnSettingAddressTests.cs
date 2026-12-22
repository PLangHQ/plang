namespace PLang.Tests.Runtime.App.Settings;

/// An actor's own setting is bound to its address by what its signature covers: no hash covers a name, but every hash
/// covers the type, and an own setting's type is its class, whose one address is the type's name. A signed own row
/// moved to another slot is read as the class it is (or not found there), never as the slot's.
public class OwnSettingAddressTests
{
    [Test] public async Task EveryOwnSetting_HasOneAddress_AndItsTypeIsNamedByIt()
    {
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        var settings = app.actor.list.System.Context.Setting;
        var own = typeof(global::app.type.item.setting.@this).Assembly.GetTypes()
            .Where(type => System.Attribute.IsDefined(type, typeof(global::app.type.item.setting.OwnAttribute)))
            .ToList();

        await Assert.That(own).IsNotEmpty();
        foreach (var @class in own)
        {
            var address = settings.Address(@class);
            await Assert.That(settings.Of(address)).IsEqualTo(@class);
            await Assert.That(app.type.list[@class].Name).IsEqualTo(address);
        }
    }
}
