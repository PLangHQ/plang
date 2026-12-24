using System.Net;
using app.module.http;
using app.module.http.code;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>A secret in an upload, however its content goes: one the step names is sent, one inside something bigger
/// stops it before anything is sent. A file no format knows holds a secret's characters as a text file does.</summary>
public class SensitiveUploadTests : SensitiveFixture
{
    private sealed class Wire : HttpMessageHandler
    {
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") };
        }
    }

    private readonly Wire _wire = new();

    private async Task Held(string characters = Password)
    {
        App.Code.Register<IHttp>(new Default(_wire) { Name = "wire" });
        App.Code.SetDefault<IHttp>("wire");
        await Ctx.Variable.Set(new global::app.data.@this("password", Sensitive(characters), context: Ctx));
        await Run("variable.set(Name=%form%, Value={\"user\": \"ingi\", \"password\": %password%})");
        await IsSecret("form.password");
    }

    private Task<global::app.data.@this> Uploads(string content, string? way)
        => Run($"http.upload(Url=\"http://api.test/x\", Content={content}{(way == null ? "" : $", As=\"{way}\"")}, Unsigned=true)");

    [Test]
    [Arguments("%password%", null)]
    [Arguments("%password%", "Text")]
    [Arguments("%password%", "Form")]
    [Arguments("\"key=%password%\"", null)]
    [Arguments("{\"code\": %password%}", null)]
    [Arguments("{\"code\": %password%}", "Form")]
    public async Task ANamedSecret_IsItsCharacters(string content, string? way)
    {
        await Held();

        var result = await Uploads(content, way);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(_wire.Body!).Contains(Password);
        await Assert.That(_wire.Body!).DoesNotContain("****");
    }

    [Test]
    [Arguments("%form%", null)]
    [Arguments("%form%", "Text")]
    [Arguments("%form%", "Form")]
    [Arguments("{\"data\": %form%}", "Form")]
    public async Task ASecretInside_Stops_AndSendsNothing(string content, string? way)
    {
        await Held();

        await StopsKeeping(await Uploads(content, way));

        await Assert.That(_wire.Body).IsNull();
    }

    [Test]
    [Arguments(null)]
    [Arguments("Text")]
    [Arguments("Form")]
    public async Task ATextWithNoSecret_IsSentAsItIs(string? way)
    {
        await Held();

        var result = await Uploads("\"hello\"", way);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(_wire.Body!).Contains("hello");
    }

    // @ in what a step writes names a file; a secret that begins with one is only itself
    [Test]
    public async Task ASecretBeginningWithAt_IsSent_NotReadAsAFile()
    {
        await Held("@notes.txt");
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(Dir, "notes.txt"), "from the file");

        var result = await Uploads("{\"code\": %password%}", "Form");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(_wire.Body!).Contains("@notes.txt");
        await Assert.That(_wire.Body!).DoesNotContain("from the file");
    }

    // a file's name isn't a place for a secret
    [Test]
    [Arguments("%password%", "File")]
    [Arguments("{\"code\": \"@%password%\"}", "Form")]
    public async Task AFilesName_IsNoSecret(string content, string way)
    {
        await Held();

        await StopsKeeping(await Uploads(content, way));

        await Assert.That(_wire.Body).IsNull();
    }

    [Test]
    [Arguments("key.bin")]
    [Arguments("key.weird")]
    public async Task AFileNoFormatKnows_HoldsANamedSecretsCharacters_AndStopsForOneInside(string file)
    {
        await Held();

        var saved = await Run($"file.save(Path=\"/{file}\", Value=%password%)");

        await Assert.That(saved.Success).IsTrue().Because(Why(saved));
        await Assert.That(await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, file))).IsEqualTo(Password);
        await StopsKeeping(await Run($"file.save(Path=\"/inside{file}\", Value=%form%)"));
        await Assert.That(System.IO.File.Exists(System.IO.Path.Combine(Dir, "inside" + file))).IsFalse();
    }
}
