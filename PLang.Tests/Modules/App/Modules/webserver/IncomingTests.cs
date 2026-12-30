namespace PLang.Tests.App.Modules.webserver;

/// <summary>What comes in: its size, its time, what it is read as, what is taken without a signature.</summary>
public class IncomingTests : ServerFixture
{
    // on a real port. declared: a Content-Length over the limit, 413 before the body is read; streamed: no length, 413
    // as soon as it is over; gzip: over the limit once unpacked, 413; exact: 16 kb to the byte, taken
    [Test]
    [Arguments("declared", 413)]
    [Arguments("streamed", 413)]
    [Arguments("gzip", 413)]
    [Arguments("exact", 200)]
    public async Task TheSizeIsCountedAsItComes_AndAsItUnpacks(string body, int status) => Assert.Fail("Not implemented");

    // `max 20 mb` and `max 1 kb` on a route: the route's own holds, larger or smaller than the setting
    [Test]
    [Arguments("20 mb", 100_000, 200)]
    [Arguments("1 kb", 2_000, 413)]
    public async Task ARoutesOwnSize_ReplacesTheSetting(string max, int bytes, int status) => Assert.Fail("Not implemented");

    // on a real port, the time set small through the setting: a slow body, a slow goal and work started `in parallel`
    // each count in it. 503, or the answer is cut when something has been written
    [Test]
    [Arguments("slow body")]
    [Arguments("slow goal")]
    [Arguments("work in parallel")]
    [Arguments("slow goal after a write")]
    public async Task TheTimeHoldsTheWholeRequest(string slow) => Assert.Fail("Not implemented");

    // %!user.data%: a form is a dict; a form with a file is a dict with the file as its bytes; json is what it is;
    // plain bytes are binary; no body and no query is empty
    [Test]
    [Arguments("form", "dict")]
    [Arguments("form with a file", "dict")]
    [Arguments("json object", "dict")]
    [Arguments("json list", "list")]
    [Arguments("bytes", "binary")]
    [Arguments("nothing", "")]
    public async Task WhatWasSent_IsReadByWhatItIs(string body, string type) => Assert.Fail("Not implemented");

    [Test]
    [Arguments("broken")]
    [Arguments("too deep")]
    public async Task JsonThatDoesNotRead_IsA400(string json) => Assert.Fail("Not implemented");

    // a form's a=1&a=2 is a list under a; a.b=1 and !x=1 are fields of those names, never a path or a member of plang's
    [Test]
    [Arguments("a=1&a=2", "a")]
    [Arguments("a.b=1", "a.b")]
    [Arguments("!x=1", "!x")]
    public async Task AFormsNames_AreNames_NeverAPath(string form, string name) => Assert.Fail("Not implemented");

    // a route without `no signature`: 401, the body isn't read and no request app is made. Nothing in X-Signature is
    // taken yet
    [Test]
    [Arguments("PUT", null)]
    [Arguments("PATCH", null)]
    [Arguments("DELETE", null)]
    [Arguments("POST", null)]
    [Arguments("PUT", "made-up")]
    [Arguments("PATCH", "made-up")]
    [Arguments("DELETE", "made-up")]
    [Arguments("POST", "made-up")]
    public async Task WhatWrites_WithoutASignature_IsA401(string method, string? signature)
    {
        await Saved("Page", "file.save(Path=\"ran.txt\", Value=\"ran\")", "output.write(Data=\"ran\")");
        var server = await Serve($"route.add(Path=\"/save\", Goal=goal.call(Name=\"Page\"), Method={method})");

        // a sender that waits to be asked for its body, and a body that never comes: the answer is there all the same
        string[] head = [$"{method} /save HTTP/1.1", "Host: x", "Connection: close", "Content-Length: 100", "Expect: 100-continue"];
        var raw = await RawHead(server, signature == null ? head : [.. head, $"X-Signature: {signature}"]);

        // the first line that comes back is the 401: the body was never asked for
        await Assert.That(Status(raw)).IsEqualTo(401).Because(raw);
        await Assert.That(raw).DoesNotContain("100 Continue");
        await Assert.That(IsThere("ran.txt")).IsFalse();

        var answer = await Asked(server, method, "/save");
        await Assert.That(answer.Status).IsEqualTo(401);
        await Assert.That(answer.Text).IsEmpty();
        await Assert.That(await MakesAnApp(server, method, "/save")).IsFalse();
    }

    // HEAD on a GET route: the headers alone
    [Test]
    public async Task Head_IsTheHeadersAlone() => Assert.Fail("Not implemented");

    // OPTIONS: a 405 that says which methods the address has
    [Test]
    public async Task Options_IsA405_SayingTheMethods() => Assert.Fail("Not implemented");
}
