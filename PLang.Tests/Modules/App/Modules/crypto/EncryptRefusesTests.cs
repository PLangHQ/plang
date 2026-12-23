namespace PLang.Tests.App.Modules.crypto;

/// <summary>
/// plang has no encryption: <c>encrypt</c> and <c>decrypt</c> refuse, saying so. They never answer what they were given
/// as if it were encrypted.
/// </summary>
public class EncryptRefusesTests
{
    [Test]
    [Arguments("encrypt", "EncryptNotSupported")]
    [Arguments("decrypt", "DecryptNotSupported")]
    public async Task TheAction_Refuses_AndAnswersNothing(string name, string key)
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-crypto-" + System.Guid.NewGuid().ToString("N")[..8])).Testing();
        var context = app.actor.list.User.Context;
        await context.Variable.Set("password", new global::app.type.item.binary.@this("hunter2"u8.ToArray(), app.type.list["binary"]));

        var result = await (await context.Action($"crypto.{name}(Input=%password%)")).Start(context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo(key);
        await Assert.That(result.Error.Message).Contains($"can't {name} yet");
        await Assert.That(result.Peek().IsNull).IsTrue();
    }
}
