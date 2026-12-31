namespace PLang.Tests.App.Modules.webserver;

/// <summary>The content type of the files a web page is made of.</summary>
public class FileTypeTests : ServerFixture
{
    // sent by a route with its type; the text ones say utf-8
    [Test]
    [Arguments("favicon.ico", "image/x-icon")]
    [Arguments("app.mjs", "text/javascript; charset=utf-8")]
    [Arguments("made.wasm", "application/wasm")]
    [Arguments("words.vtt", "text/vtt; charset=utf-8")]
    [Arguments("site.webmanifest", "application/manifest+json; charset=utf-8")]
    public async Task AWebFile_IsSentAsItsType(string name, string type)
    {
        Put("site/" + name, "what it holds");
        var server = await Serve(Static("/site/*"));

        using var answer = await Ask(server, "/site/" + name);

        await Assert.That((int)answer.StatusCode).IsEqualTo(200);
        await Assert.That(Header(answer, "Content-Type")).IsEqualTo(type);
        await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo("what it holds");
    }
}
