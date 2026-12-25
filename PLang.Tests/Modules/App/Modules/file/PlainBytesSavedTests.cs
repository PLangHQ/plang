using System.Net;
using app.module.http;
using app.module.http.code;

namespace PLang.Tests.App.Modules.file;

/// <summary>
/// Plain bytes a program saves land as they are, whether or not anything has read them, and whatever the file is called.
/// A value that is more than its bytes goes through the file's format, and one nobody has read isn't read to ask.
/// </summary>
public class PlainBytesSavedTests : variable.NeverSetFixture
{
    // no text, and no json
    private static readonly byte[] Photo = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x22, 0x5C, 0x0A, 0xFE];

    // spaces, a number and an order that writing it again would change
    private const string Json = "{ \"b\" : 1.50,\n   \"a\":[ 1,2 ] }\n";

    private sealed class Wire: HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var isJson = request.RequestUri!.AbsolutePath == "/json";
            var content = new ByteArrayContent(isJson ? System.Text.Encoding.UTF8.GetBytes(Json) : Photo);
            content.Headers.ContentType = new(isJson ? "application/json" : "application/octet-stream");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }

    private string File(string name) => System.IO.Path.Combine(Dir, name);

    private async Task Ok(params string[] steps)
    {
        var ran = await Run(steps);
        await Assert.That(ran.Success).IsTrue().Because(Why(ran));
    }

    // %b% is what the step answered; read, it is the value that made of itself
    private async Task Given(string step, bool read)
    {
        await System.IO.File.WriteAllBytesAsync(File("photo.jpg"), Photo);
        await System.IO.File.WriteAllBytesAsync(File("photo.bin"), Photo);
        App.Code.Register<IHttp>(new Default(new Wire()) { Name = "wire" });
        App.Code.SetDefault<IHttp>("wire");
        await Ok(step, "variable.set(Name=%b%, Value=%!data%)");
        if (read) await (await Ctx.Variable.Get("b")).Value();
    }

    private const string AsBinary = "file.read(Path=\"photo.jpg\", Type=\"binary\")";
    private const string AFile = "file.read(Path=\"photo.bin\")";
    // bytes have nothing a variable fills
    private const string ATemplate = "file.read(Path=\"photo.bin\", Template=\"plang\")";
    private const string AnAnswer = "http.request(Url=\"http://api.test/photo\", Unsigned=true)";

    [Test]
    [MatrixDataSource]
    public async Task PlainBytes_LandAsTheyAre(
        [Matrix(AsBinary, AFile, ATemplate, AnAnswer)] string step,
        [Matrix(false, true)] bool read,
        [Matrix("copy.txt", "copy.json", "copy.plang", "copy.bin", "copy.jpg")] string to)
    {
        await Given(step, read);

        await Ok($"file.save(Path=\"{to}\", Value=%b%)");

        await Assert.That(await System.IO.File.ReadAllBytesAsync(File(to))).IsEquivalentTo(Photo);
    }

    // the bytes a program wrote inside a dict, kept in a plang file and read back
    [Test]
    [Arguments("copy.txt")]
    [Arguments("copy.json")]
    public async Task PlainBytesInsideAValue_LandAsTheyAre(string to)
    {
        await Given(AsBinary, read: true);
        await Ok("variable.set(Name=%d%, Value={\"photo\": %b%})", "file.save(Path=\"d.plang\", Value=%d%)",
            "file.read(Path=\"d.plang\")", "variable.set(Name=%e%, Value=%!data%)");

        await Ok($"file.save(Path=\"{to}\", Value=%e.photo%)");

        await Assert.That(await System.IO.File.ReadAllBytesAsync(File(to))).IsEquivalentTo(Photo);
    }

    // json nobody has read is saved as it came, its spaces and its numbers too
    [Test]
    [Arguments("file.read(Path=\"in.json\")")]
    [Arguments("http.request(Url=\"http://api.test/json\", Unsigned=true)")]
    public async Task UnreadJson_SavedAsJson_IsAsItCame(string step)
    {
        await System.IO.File.WriteAllTextAsync(File("in.json"), Json);
        await Given(step, read: false);

        await Ok("file.save(Path=\"out.json\", Value=%b%)");

        await Assert.That(await System.IO.File.ReadAllTextAsync(File("out.json"))).IsEqualTo(Json);
    }

    // json that doesn't parse is never found out by a save, since a save doesn't read it
    [Test]
    public async Task UnreadJson_IsNotReadToAsk()
    {
        await System.IO.File.WriteAllTextAsync(File("in.json"), "{ not json");

        await Ok("file.read(Path=\"in.json\")", "variable.set(Name=%j%, Value=%!data%)", "file.save(Path=\"out.txt\", Value=%j%)");

        await Assert.That(await System.IO.File.ReadAllTextAsync(File("out.txt"))).IsEqualTo("{ not json");
    }
}
