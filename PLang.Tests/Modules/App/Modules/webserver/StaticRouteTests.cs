namespace PLang.Tests.App.Modules.webserver;

/// <summary>Which static route answers an address, and what a route takes.</summary>
public class StaticRouteTests : ServerFixture
{
    // /img/**, /img/*, /img/icon-*.png, /img/logo.png, and /** beside a goal's /product/%id%: the most exact one
    // answers, whatever order they were added in (each route tells itself apart by its cache)
    [Test]
    [Arguments("as written")]
    [Arguments("backwards")]
    [Arguments("the widest in the middle")]
    public async Task TheMostExactRoute_Answers_WhateverTheOrder(string order)
    {
        string[] route = [Static("/**", "1d"), Static("/img/**", "2d"), Static("/img/*", "3d"), Static("/img/icon-*.png", "4d"),
            Static("/img/logo.png", "5d"), Route("/product/%id%", "Show")];
        if (order == "backwards") route = route.Reverse().ToArray();
        if (order == "the widest in the middle") route = [route[3], route[1], route[5], route[0], route[4], route[2]];
        foreach (var name in new[] { "about.txt", "img/sub/deep.png", "img/other.png", "img/icon-a.png", "img/logo.png", "product/5" }) Put(name, name);
        await Saved("Show", "output.write(Data=\"goal %id%\")");
        var server = await Serve(route);

        foreach (var (path, days) in new[] { ("/about.txt", 1), ("/img/sub/deep.png", 2), ("/img/other.png", 3), ("/img/icon-a.png", 4), ("/img/logo.png", 5) })
        {
            using var answer = await Ask(server, path);
            await Assert.That(Header(answer, "Cache-Control")).IsEqualTo($"max-age={days * 86400}").Because(path);
            await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo(path[1..]);
        }
        // the file product/5 is there too, and the goal's address is the more exact
        await Assert.That(await Get(server, "/product/5")).IsEqualTo((200, "goal 5"));
    }

    // the most exact route has no such file, a wider one has: 404, no other route is asked
    [Test]
    public async Task TheMostExactRouteHasNoSuchFile_Is404()
    {
        Put("img/logo.png", "logo");
        await Saved("Any", "output.write(Data=\"any %name%\")");
        var server = await Serve(Static("/img/*"), Static("/**"), Route("/%folder%/%name%", "Any"));

        // /%folder%/%name% has something for it, /img/* is the more exact
        await Assert.That(await Get(server, "/img/nothing.png")).IsEqualTo((404, ""));
        await Assert.That(await Get(server, "/img/logo.png")).IsEqualTo((200, "logo"));
        await Assert.That(await Get(server, "/other/nothing.png")).IsEqualTo((200, "any nothing.png"));
    }

    // a POST is a 405 that says GET and HEAD
    [Test]
    public async Task APostToAStaticAddress_Is405_SayingGetAndHead()
    {
        Put("a.txt", "a");
        var server = await Serve(Static("/a.txt"));

        using var answer = await Client.PostAsync(Url(server, "/a.txt"), new StringContent("x"));

        await Assert.That((int)answer.StatusCode).IsEqualTo(405);
        await Assert.That(Header(answer, "Allow")).IsEqualTo("GET, HEAD");
        await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo("");
    }

    // a HEAD gets the headers alone, with the file's length
    [Test]
    public async Task AHead_GetsTheHeadersAndTheLength_AndNoBody()
    {
        Put("logo.png", "twelve bytes");
        var server = await Serve(Static("/logo.png"));
        using var got = await Ask(server, "/logo.png");

        var raw = await Raw(server, "HEAD /logo.png HTTP/1.1", "Host: localhost", "Connection: close");

        await Assert.That(Status(raw)).IsEqualTo(200);
        foreach (var name in new[] { "Content-Length", "Content-Type", "ETag", "Last-Modified", "Cache-Control", "Accept-Ranges" })
            await Assert.That(raw).Contains($"{name}: {Header(got, name)}\r\n");
        await Assert.That(raw).Contains("Content-Length: 12\r\n");
        // nothing after the head
        await Assert.That(raw).EndsWith("\r\n\r\n").And.DoesNotContain("twelve");
    }

    // the same static address added again with another cache: the later one holds
    [Test]
    public async Task TheSameAddressAddedAgain_TheLaterCacheHolds()
    {
        Put("a.txt", "a");
        var server = await Serve(Static("/a.txt", "1d"), Static("/a.txt", "2d"));

        using var answer = await Ask(server, "/a.txt");

        await Assert.That(Header(answer, "Cache-Control")).IsEqualTo("max-age=172800");
    }

    // removed: 404
    [Test]
    public async Task ARemovedStaticRoute_Is404()
    {
        Put("a.txt", "a");
        Put("b.txt", "b");
        var server = await Serve("route.static(Path=[\"/a.txt\", \"/b.txt\"])", "route.remove(Path=\"/a.txt\")");

        await Assert.That(await Get(server, "/a.txt")).IsEqualTo((404, ""));
        await Assert.That(await Get(server, "/b.txt")).IsEqualTo((200, "b"));
    }
}
