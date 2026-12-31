# An api's answer sent on unread: the first red tests of 62

Bob asks an api and sends its json on, unread. Anna saves it, and her next run can't read the file (`DataHashMismatch`). With the app's own key the save is refused (`SignedFormNotKept`).

runtime2 bd90c71a3 and `encryption` 7e480f127 do the same, by one probe run on both (saved open; encrypting is only on `encryption`):

| the api answers | Anna reads it before the save | next run |
|---|---|---|
| `{"a": 5}` | no | `DataHashMismatch` |
| `{"a": 5}` | yes | `DataHashMismatch` |
| `5` | yes | `DataHashMismatch` |

```
Bob signed             {"@schema":"data","type":{"name":"item","kind":"json"},"value":{"a":5}}
saved, never read      {"@schema":"data","type":{"name":"item","kind":"json"},"value":{"a":{"type":{"name":"number","kind":"long"},"value":5}}}
saved, read            {"@schema":"data","type":{"name":"dict"},"value":{"a":{"type":{"name":"number","kind":"long"},"value":5}}}
```

The first row is not in the test below, which always reads before it saves: add it.

## For who plans it

Keep the bytes a signed value came as beside the value read from them, and let a save write those bytes for as long as the value is unchanged.
To work out: what drops them (any change that drops the signature), what they cost in memory for a large value, and that a save writes them even when nobody has read the value. Not tried.

## The test

`PLang.Tests/Modules/App/Modules/crypto/EncryptionTests.Json.cs`, 4 rows, all red on `encryption` 7e480f127.

```csharp
using HttpTestServer = PLang.Tests.App.Types.PathTests.Http.HttpTestServer;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>An api's answer sent on to a friend by somebody who never read it.</summary>
public partial class EncryptionTests
{
    // Bob asks an api and sends its answer on, unread. Anna reads it and saves it, and her next run reads it, with Bob's
    // signature on it
    [Test]
    [Arguments("{\"a\": 5}", ".a", false)]
    [Arguments("{\"a\": 5}", ".a", true)]
    [Arguments("5", "", false)]
    [Arguments("5", "", true)]
    public async Task AnApisAnswer_SentOnUnread_ReadAndSaved_OpensInTheNextRun(string answer, string at, bool encrypted)
    {
        using var server = new HttpTestServer();
        var url = server.MapStoredBody(System.Text.Encoding.UTF8.GetBytes(answer), "application/json");
        At(Bob);
        await _app.Give(Ctx.Url(url));
        await Into("order", $"http.request(Url=\"{url}\")");
        var held = (await Ctx.Variable.Get("order")).Peek();
        var message = await Wire("order");
        await Assert.That(ReferenceEquals((await Ctx.Variable.Get("order")).Peek(), held)).IsTrue();
        var bob = await PublicKey(Bob);

        await Arrives(message);
        await (await Ctx.Variable.Get("got")).Value();
        await Assert.That(await Read("got" + at)).IsEqualTo("5");
        var saved = await Run($"file.save(Path=\"kept.plang\", Value=%got%{(encrypted ? ", Encryption={}" : "")})");
        var sent = Unsigned(System.Text.Json.Nodes.JsonNode.Parse(message)!).ToJsonString();
        await Assert.That(saved.Success).IsTrue().Because($"{saved.Error?.Key}; Bob held {held.GetType().FullName} and sent {sent}");
        var file = Unsigned(System.Text.Json.Nodes.JsonNode.Parse(System.IO.File.ReadAllBytes(File("kept.plang")))!).ToJsonString();
        await NextRun();
        await Ctx.Variable.Set("kept", await Run("file.read(Path=\"kept.plang\")"));

        var kept = await Ctx.Variable.Get("kept");
        await kept.Value();
        await Assert.That(kept.Success).IsTrue().Because($"{kept.Error?.Key}; Bob sent {sent}, the file holds {file}");
        await Assert.That(await Read("kept" + at)).IsEqualTo("5");
        await Assert.That(kept.Signature!.First.Identity.PublicKey).IsEqualTo(bob);
    }
}
```
