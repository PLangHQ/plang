namespace PLang.Tests.App.Modules.webserver;

/// <summary>What a static file is sent as: its type, whether the browser has it already, the part it asked for, packed or
/// not, and streamed from the disk.</summary>
public class FileSentTests : ServerFixture
{
    // its own type, utf-8 said where it is text; a name with no known ending is application/octet-stream
    [Test]
    [Arguments("page.html", "text/html; charset=utf-8")]
    [Arguments("site.css", "text/css; charset=utf-8")]
    [Arguments("app.js", "text/javascript; charset=utf-8")]
    [Arguments("data.json", "application/json; charset=utf-8")]
    [Arguments("icon.svg", "image/svg+xml; charset=utf-8")]
    [Arguments("logo.png", "image/png")]
    [Arguments("film.mp4", "video/mp4")]
    [Arguments("terms.pdf", "application/pdf")]
    [Arguments("thing.xyzzy", "application/octet-stream")]
    [Arguments("noending", "application/octet-stream")]
    public async Task AFile_IsSentAsItsType(string name, string type)
    {
        Put(name, "content");
        var server = await Serve(Static("/**"));

        using var answer = await Ask(server, "/" + name);

        await Assert.That(Header(answer, "Content-Type")).IsEqualTo(type);
        await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo("content");
    }

    // an empty file, and a name with a space, é, # or % in it (asked percent-encoded): sent, byte for byte
    [Test]
    [Arguments("empty.txt")]
    [Arguments("two words.txt")]
    [Arguments("café.txt")]
    [Arguments("a#b.txt")]
    [Arguments("100%.txt")]
    public async Task AnEmptyFileOrAnOddName_IsSent(string name)
    {
        byte[] content = name == "empty.txt" ? [] : [0xEF, 0xBB, 0xBF, 0, 255, 13, 10, 200];
        Put(name, content);
        var server = await Serve(Static("/**"));

        using var answer = await Ask(server, "/" + System.Uri.EscapeDataString(name));

        await Assert.That((int)answer.StatusCode).IsEqualTo(200);
        await Assert.That((await answer.Content.ReadAsByteArrayAsync()).SequenceEqual(content)).IsTrue();
        await Assert.That(Header(answer, "Content-Length")).IsEqualTo(content.Length.ToString());
    }

    // 304 with no body for the tag it was given, among several, and for *; the whole file for another; If-Modified-Since
    // of the file's time is a 304; one that doesn't read is the whole file; where the two disagree, the tag decides
    [Test]
    [Arguments("its tag", 304)]
    [Arguments("several tags, its own among them", 304)]
    [Arguments("*", 304)]
    [Arguments("another tag", 200)]
    [Arguments("If-Modified-Since its time", 304)]
    [Arguments("If-Modified-Since before its time", 200)]
    [Arguments("If-Modified-Since that is no date", 200)]
    [Arguments("its tag, and an older date", 304)]
    [Arguments("another tag, and its time", 200)]
    public async Task AFileTheBrowserHas_Is304_AndTheTagDecides(string header, int status)
    {
        System.IO.File.SetLastWriteTimeUtc(Put("logo.png", "content"), new(2026, 5, 4, 3, 2, 1, 500, System.DateTimeKind.Utc));
        var server = await Serve(Static("/logo.png", "1d"));
        using var first = await Ask(server, "/logo.png");
        var (tag, time) = (Header(first, "ETag")!, Header(first, "Last-Modified")!);
        await Assert.That(time).IsEqualTo("Mon, 04 May 2026 03:02:01 GMT");
        const string before = "Sun, 03 May 2026 03:02:01 GMT";
        string[] asked = header switch
        {
            "its tag" => [$"If-None-Match: {tag}"],
            "several tags, its own among them" => [$"If-None-Match: \"a\", W/{tag}, \"b\""],
            "*" => ["If-None-Match: *"],
            "another tag" => ["If-None-Match: \"a\""],
            "If-Modified-Since its time" => [$"If-Modified-Since: {time}"],
            "If-Modified-Since before its time" => [$"If-Modified-Since: {before}"],
            "If-Modified-Since that is no date" => ["If-Modified-Since: yesterday"],
            "its tag, and an older date" => [$"If-None-Match: {tag}", $"If-Modified-Since: {before}"],
            _ => ["If-None-Match: \"a\"", $"If-Modified-Since: {time}"],
        };

        using var answer = await Ask(server, "/logo.png", "GET", asked);

        await Assert.That((int)answer.StatusCode).IsEqualTo(status);
        await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo(status == 304 ? "" : "content");
        // what the browser keeps is told anew
        foreach (var name in new[] { "ETag", "Last-Modified", "Cache-Control" })
            await Assert.That(Header(answer, name)).IsEqualTo(Header(first, name));
    }

    // sent anew with a new tag, also when its size is the same
    [Test]
    [Arguments("another size")]
    [Arguments("the same size")]
    public async Task AChangedFile_IsSentAnew_WithANewTag(string change)
    {
        Put("logo.png", "one");
        var server = await Serve(Static("/logo.png"));
        using var first = await Ask(server, "/logo.png");
        var tag = Header(first, "ETag")!;
        await Task.Delay(20);
        var content = change == "the same size" ? "two" : "another";
        Put("logo.png", content);

        using var answer = await Ask(server, "/logo.png", "GET", $"If-None-Match: {tag}");

        await Assert.That((int)answer.StatusCode).IsEqualTo(200);
        await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo(content);
        await Assert.That(Header(answer, "ETag")).IsNotEqualTo(tag);
    }

    // no cache: the browser asks each time; cache 30 days: max-age=2592000; with an event on the file's address,
    // private in both
    [Test]
    [Arguments(null, false)]
    [Arguments("30d", false)]
    [Arguments(null, true)]
    [Arguments("30d", true)]
    public async Task CacheSaysHowLongTheBrowserKeepsIt_PrivateWhenGuarded(string? cache, bool guarded)
    {
        Put("video/film.mp4", "film");
        await Saved("Guard", "variable.set(Name=%x%, Value=1)");
        var server = await Serve([Static("/video/*", cache), .. guarded ? new[] { On("before", "Guard", "/video/**") } : []]);

        using var answer = await Ask(server, "/video/film.mp4");

        await Assert.That(Header(answer, "Cache-Control")).IsEqualTo((guarded ? "private, " : "") + (cache == null ? "no-cache" : "max-age=2592000"));
    }

    // 206 with that part
    [Test]
    [Arguments("bytes=0-99")]
    [Arguments("bytes=100-")]
    [Arguments("bytes=-100")]
    [Arguments("bytes=100-99999")]
    public async Task APartAskedFor_Is206_WithThatPart(string range)
    {
        var content = Enumerable.Range(0, 1000).Select(at => (byte)(at * 7 % 251)).ToArray();
        Put("film.mp4", content);
        var server = await Serve(Static("/film.mp4"));
        var (from, to) = range switch { "bytes=0-99" => (0, 99), "bytes=100-" => (100, 999), "bytes=-100" => (900, 999), _ => (100, 999) };

        using var answer = await Ask(server, "/film.mp4", "GET", $"Range: {range}");

        await Assert.That((int)answer.StatusCode).IsEqualTo(206);
        await Assert.That(Header(answer, "Content-Range")).IsEqualTo($"bytes {from}-{to}/1000");
        await Assert.That(Header(answer, "Content-Length")).IsEqualTo($"{to - from + 1}");
        await Assert.That((await answer.Content.ReadAsByteArrayAsync()).SequenceEqual(content[from..(to + 1)])).IsTrue();
    }

    // a start after the file's end: 416, with the length
    [Test]
    public async Task APartThatStartsAfterTheEnd_Is416_WithTheLength()
    {
        Put("film.mp4", "0123456789");
        var server = await Serve(Static("/film.mp4"));

        using var answer = await Ask(server, "/film.mp4", "GET", "Range: bytes=10-");

        await Assert.That((int)answer.StatusCode).IsEqualTo(416);
        await Assert.That(Header(answer, "Content-Range")).IsEqualTo("bytes */10");
        await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo("");
    }

    // several parts, or one that doesn't read (a number too long to hold too): the whole file, 200
    [Test]
    [Arguments("bytes=0-1,5-6")]
    [Arguments("bytes=abc")]
    [Arguments("bytes=9-3")]
    [Arguments("bytes=99999999999999999999-")]
    [Arguments("lines=1-2")]
    public async Task SeveralPartsOrOneThatDoesntRead_IsTheWholeFile(string range)
    {
        Put("film.mp4", "0123456789");
        var server = await Serve(Static("/film.mp4"));

        using var answer = await Ask(server, "/film.mp4", "GET", $"Range: {range}");

        await Assert.That((int)answer.StatusCode).IsEqualTo(200);
        await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo("0123456789");
    }

    // If-Range that fits gives the part, one that doesn't the whole file
    [Test]
    [Arguments(true, 206)]
    [Arguments(false, 200)]
    public async Task IfRange_GivesThePartOnlyWhenItFits(bool fits, int status)
    {
        Put("film.mp4", "0123456789");
        var server = await Serve(Static("/film.mp4"));
        using var first = await Ask(server, "/film.mp4");

        foreach (var given in fits ? new[] { Header(first, "ETag"), Header(first, "Last-Modified") }
            : ["\"a\"", "W/" + Header(first, "ETag"), "Sun, 03 May 2020 03:02:01 GMT"])
        {
            using var answer = await Ask(server, "/film.mp4", "GET", "Range: bytes=2-4", $"If-Range: {given}");

            await Assert.That((int)answer.StatusCode).IsEqualTo(status).Because(given!);
            await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo(fits ? "234" : "0123456789");
        }
    }

    // a text file, asked with gzip or br, is packed, has another tag and unpacks to the file
    [Test]
    [Arguments("gzip")]
    [Arguments("br")]
    public async Task ATextFile_IsPacked_ForWhoTakesIt(string encoding)
    {
        var content = string.Concat(Enumerable.Range(0, 40_000).Select(at => $"line {at}\n"));
        Put("site.css", content);
        var server = await Serve(Static("/site.css"));
        using var plain = await Ask(server, "/site.css");

        using var answer = await Ask(server, "/site.css", "GET", $"Accept-Encoding: {encoding}");

        await Assert.That(Header(answer, "Content-Encoding")).IsEqualTo(encoding);
        await Assert.That(Header(answer, "Vary")).IsEqualTo("Accept-Encoding");
        await Assert.That(Header(answer, "ETag")).IsNotEqualTo(Header(plain, "ETag"));
        var packed = await answer.Content.ReadAsByteArrayAsync();
        await Assert.That(packed.Length).IsLessThan(content.Length / 2);
        using System.IO.Stream unpacked = encoding == "br"
            ? new System.IO.Compression.BrotliStream(new System.IO.MemoryStream(packed), System.IO.Compression.CompressionMode.Decompress)
            : new System.IO.Compression.GZipStream(new System.IO.MemoryStream(packed), System.IO.Compression.CompressionMode.Decompress);
        await Assert.That(await new System.IO.StreamReader(unpacked).ReadToEndAsync()).IsEqualTo(content);
        // the packed one is what this browser has
        using var again = await Ask(server, "/site.css", "GET", $"Accept-Encoding: {encoding}", $"If-None-Match: {Header(answer, "ETag")}");
        await Assert.That((int)again.StatusCode).IsEqualTo(304);
    }

    // as it is: no Accept-Encoding, q=0, a picture, a part of a text file; Vary is said wherever packing could have
    // changed the answer
    [Test]
    [Arguments("neither taken", true)]
    [Arguments("q=0", true)]
    [Arguments("a picture", false)]
    [Arguments("a part of a text file", true)]
    public async Task OtherwiseAFile_IsSentAsItIs_WithVaryWherePackingCouldHave(string asked, bool vary)
    {
        var content = string.Concat(Enumerable.Range(0, 1000).Select(at => $"line {at}\n"));
        var name = asked == "a picture" ? "logo.png" : "site.css";
        Put(name, content);
        var server = await Serve(Static("/**"));

        using var answer = await Ask(server, "/" + name, "GET", asked switch
        {
            "neither taken" => [],
            "q=0" => ["Accept-Encoding: gzip;q=0, br;q=0, *;q=0"],
            "a picture" => ["Accept-Encoding: gzip, br"],
            _ => ["Accept-Encoding: gzip, br", "Range: bytes=5-104"],
        });

        await Assert.That(Header(answer, "Content-Encoding")).IsNull();
        await Assert.That(Header(answer, "Vary")).IsEqualTo(vary ? "Accept-Encoding" : null);
        await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo(asked == "a part of a text file" ? content[5..105] : content);
    }

    // 200 MB, made in the test and deleted: what is allocated while it is sent stays a few MB
    [Test, NotInParallel]
    public async Task ABigFile_IsNeverHeldInMemory()
    {
        const long length = 200L << 20;
        PutBig("film.mp4", length);
        PutBig("big.css", length);
        var server = await Serve(Static("/**"));
        await Read(server, "/film.mp4");

        var (allocated, sent) = await Read(server, "/film.mp4");

        await Assert.That(sent).IsEqualTo(length);
        await Assert.That(allocated).IsLessThan(8L << 20);

        // nor one packed as it is sent
        var before = System.GC.GetTotalAllocatedBytes(precise: true);
        using var answer = await Ask(server, "/big.css", "GET", "Accept-Encoding: gzip");
        await answer.Content.CopyToAsync(System.IO.Stream.Null);
        await Assert.That(Header(answer, "Content-Encoding")).IsEqualTo("gzip");
        await Assert.That(System.GC.GetTotalAllocatedBytes(precise: true) - before).IsLessThan(8L << 20);
    }

    // request.timeout set small and the file read slowly: sent whole
    [Test]
    public async Task AFileThatTakesLongerThanTheTimeout_IsSentWhole()
    {
        // more than what lies between the two of them holds
        const long length = 40L << 20;
        PutBig("film.mp4", length);
        PutBig("video/film.mp4", length);
        await Saved("Guard", "variable.set(Name=%x%, Value=1)");
        var server = await Serve("variable.set(Name=%!webserver.setting.request.timeout%, Value=\"500ms\")", Static("/**"), On("before", "Guard", "/video/**"));

        await Task.WhenAll(new[] { "/film.mp4", "/video/film.mp4" }.Select(async path =>
        {
            using var answer = await Ask(server, path);
            await using var stream = await answer.Content.ReadAsStreamAsync();
            await Task.Delay(1500);
            var buffer = new byte[1 << 20];
            long sent = 0;
            while (await stream.ReadAsync(buffer) is > 0 and var read) sent += read;
            await Assert.That(sent).IsEqualTo(length).Because(path);
        }));
    }

    // a visitor leaves in the middle: the file can be deleted, and the server answers the next
    [Test]
    public async Task AVisitorWhoLeaves_TheFileIsLetGo()
    {
        var film = PutBig("film.mp4", 200L << 20);
        Put("a.txt", "a");
        var reported = Reported();
        var server = await Serve(Static("/**"));

        using (var answer = await Ask(server, "/film.mp4"))
        {
            await using var stream = await answer.Content.ReadAsStreamAsync();
            await stream.ReadExactlyAsync(new byte[1000]);
            // the server has it open
            if (System.OperatingSystem.IsLinux()) await Assert.That(IsOpen()).IsTrue();
        }

        if (System.OperatingSystem.IsLinux()) await Until(() => !IsOpen(), "the file let go");
        System.IO.File.Delete(film);
        await Assert.That(await Get(server, "/a.txt")).IsEqualTo((200, "a"));
        // who leaves is no trouble of the app's
        await Task.Delay(100);
        await Assert.That(reported()).IsEqualTo("");

        bool IsOpen() => System.IO.Directory.GetFiles("/proc/self/fd").Any(each =>
        {
            try { return new System.IO.FileInfo(each).LinkTarget == film; }
            catch (System.IO.IOException) { return false; }
        });
    }

    // what is held after 3,000 files, against after 300, doesn't grow
    [Test, NotInParallel]
    public async Task HeldMemory_DoesntGrowWithTheFilesSent()
    {
        for (var i = 0; i < 20; i++) Put($"{i}.css", $"file {i}");
        var server = await Serve(Static("/**"));

        await Many(300);
        var before = Held();
        await Many(2700);
        var grown = Held() - before;

        // a file that left even its smallest objects behind (1 kb of them) is over this
        await Assert.That(grown).IsLessThan(1_350_000L).Because($"2,700 files left {grown:N0} bytes");

        async Task Many(int count)
        {
            for (var sent = 0; sent < count; sent += 20)
                foreach (var (at, answer) in (await Task.WhenAll(Enumerable.Range(0, 20).Select(i => Get(server, $"/{i}.css")))).Index())
                    if (answer != (200, $"file {at}")) Assert.Fail($"{answer.Status}: {answer.Body}");
        }

        static long Held()
        {
            var least = long.MaxValue;
            for (var i = 0; i < 3; i++)
            {
                System.GC.Collect();
                System.GC.WaitForPendingFinalizers();
                least = System.Math.Min(least, System.GC.GetTotalMemory(forceFullCollection: true));
            }
            return least;
        }
    }
}
