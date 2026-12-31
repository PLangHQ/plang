namespace PLang.Tests.App.Modules.webserver;

/// <summary>The certificate and its key: read by the step that starts the server, read again when they change, and the key
/// never sent. Every one of them is made as the test runs.</summary>
public class CertificateTests : ServerFixture
{
    // the certificate and its middle one in one file: https answers, and the visitor is sent both
    [Test]
    public async Task ACertificateWithItsMiddleOne_SendsBoth()
    {
        await Saved("Page", "output.write(Data=\"here\")");
        var certificate = new MadeCertificate();
        var server = await ServeSecure([Route("/page", "Page")], certificate);

        var raw = await RawSecure(server, "GET /page HTTP/1.1", "Host: plang.test", "Connection: close");
        await Assert.That(Status(raw)).IsEqualTo(200).Because(raw);
        await Assert.That(raw).Contains("here");

        var (stream, print, beside) = await Secure(server.Port.ToInt32());
        await stream.DisposeAsync();
        await Assert.That(print).IsEqualTo(certificate.Print);
        await Assert.That(beside).IsEquivalentTo(new[] { MadeCertificate.Middle.Thumbprint });
    }

    // the step fails naming the file, nothing of the key is in the error, and no port is open
    [Test]
    [Arguments("a certificate that isn't there")]
    [Arguments("a certificate the app may not read")]
    [Arguments("a file that is no certificate")]
    [Arguments("no key named")]
    [Arguments("a key to another certificate")]
    [Arguments("a key locked with a password")]
    public async Task ACertificateThatCantBeUsed_FailsTheStep(string broken)
    {
        await Rooted();
        Listen();
        var certificate = new MadeCertificate();
        var outside = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-outside-" + System.Guid.NewGuid().ToString("N") + ".pem");
        if (broken == "a certificate the app may not read") System.IO.File.WriteAllText(outside, certificate.Text);
        else if (broken != "a certificate that isn't there")
            Put("certificate.pem", broken == "a file that is no certificate" ? "made up, and no certificate" : certificate.Text);
        Put("key.pem", broken == "a key to another certificate" ? new MadeCertificate().Key
            : broken == "a key locked with a password" ? certificate.Locked : certificate.Key);
        var secret = System.IO.File.ReadAllText(System.IO.Path.Combine(Dir, "key.pem")).Split('\n').Where(line => line.Length > 20 && !line.StartsWith('-')).ToList();
        var port = Free();

        try
        {
            var started = await StartSecure([], file: broken == "a certificate the app may not read" ? "/" + outside : "certificate.pem",
                key: broken == "no key named" ? null : "key.pem", port: port).WaitAsync(System.TimeSpan.FromSeconds(30));

            await Assert.That(started.Success).IsFalse();
            await Assert.That(started.Error!.Message).Contains(broken switch
            {
                "a certificate the app may not read" => System.IO.Path.GetFileName(outside),
                "a key to another certificate" or "a key locked with a password" => "key.pem",
                _ => "certificate.pem",
            });
            await Assert.That(started.Error.Exception).IsNull();
            var told = started.Error + started.Error.Message + string.Concat(started.Error.list.Select(each => each + each.Message));
            await Assert.That(secret).IsNotEmpty();
            await Assert.That(secret.Any(told.Contains)).IsFalse().Because(told);
            await Assert.That(await Connects(System.Net.IPAddress.Loopback, port)).IsFalse();
        }
        finally { System.IO.File.Delete(outside); }
    }

    // the server starts, and the error channel says it once
    [Test]
    [Arguments("run out")]
    [Arguments("not good yet")]
    [Arguments("for another name")]
    public async Task ACertificateOnlyABrowserMinds_StartsTheServer_AndIsSaidOnce(string what)
    {
        await Saved("Page", "output.write(Data=\"here\")");
        var reported = Reported();
        var server = await ServeSecure([Route("/page", "Page")], what switch
        {
            "run out" => new(from: -30, to: -2),
            "not good yet" => new(from: 2, to: 30),
            _ => new("other.test"),
        });

        for (var i = 0; i < 3; i++)
        {
            var raw = await RawSecure(server, "GET /page HTTP/1.1", "Host: plang.test", "Connection: close");
            await Assert.That(Status(raw)).IsEqualTo(200).Because(raw);
            // long enough for the files to be asked about again
            await Task.Delay(1100);
        }

        await Assert.That(Count(reported(), what switch { "run out" => "CertificateRunOut", "not good yet" => "CertificateNotYetGood", _ => "CertificateOfAnotherName" }))
            .IsEqualTo(1).Because(reported());
        await Assert.That(reported()).Contains("certificate.pem");
    }

    // renewed while it runs: the new one within a second or so (asked until it is there); the old one until the two fit;
    // the old one for one that doesn't read and one that is gone. Said once for a change, not at each connection
    [Test]
    [Arguments("both files")]
    [Arguments("the certificate first, the key a moment later")]
    [Arguments("one that doesn't read")]
    [Arguments("one that is gone")]
    public async Task ARenewedCertificate_IsTakenWhenItFits(string renewal)
    {
        var (first, second) = (new MadeCertificate(), new MadeCertificate());
        var reported = Reported();
        var server = await ServeSecure([], first);
        await Assert.That(await Shown(server)).IsEqualTo(first.Print);

        if (renewal == "one that is gone") System.IO.File.Delete(System.IO.Path.Combine(Dir, "certificate.pem"));
        else Put("certificate.pem", renewal == "one that doesn't read" ? "made up, and no certificate" : second.Text);
        if (renewal == "both files") Put("key.pem", second.Key);
        else
        {
            // asked about more than once by now, and the one before it stays
            for (var i = 0; i < 12; i++)
            {
                await Assert.That(await Shown(server)).IsEqualTo(first.Print);
                await Task.Delay(300);
            }
            await Assert.That(Count(reported(), "CertificateNotRenewed")).IsEqualTo(1).Because(reported());
            await Assert.That(first.IsIn(reported()) || second.IsIn(reported())).IsFalse();
            if (renewal != "the certificate first, the key a moment later") return;
            Put("key.pem", second.Key);
        }

        await IsRenewed(server, second);
        await Assert.That(Count(reported(), "CertificateNotRenewed")).IsEqualTo(renewal == "both files" ? 0 : 1).Because(reported());
    }

    // the file is a link moved to another file: in the app, the new one; out of the app with no permission, the old one,
    // nobody asked, and the error channel names the place that needs the permission
    [Test]
    [Arguments("in the app")]
    [Arguments("out of the app")]
    public async Task ACertificateThatIsALink_IsFollowedWhereItMayBe(string moved)
    {
        await Rooted();
        Listen();
        var first = new MadeCertificate();
        var second = first.Again();
        Put("one.pem", first.Text);
        Put("key.pem", first.Key);
        var link = System.IO.Path.Combine(Dir, "live.pem");
        System.IO.File.CreateSymbolicLink(link, System.IO.Path.Combine(Dir, "one.pem"));
        var reported = Reported();
        var started = await StartSecure([], file: "live.pem");
        await Assert.That(started.Success).IsTrue().Because(Why(started));
        var server = (global::app.module.webserver.type.webserver.@this)(await started.Value())!;
        await Assert.That(await Shown(server)).IsEqualTo(first.Print);

        var outside = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-outside-" + System.Guid.NewGuid().ToString("N") + ".pem");
        try
        {
            if (moved == "out of the app") System.IO.File.WriteAllText(outside, second.Text);
            else Put("two.pem", second.Text);
            System.IO.File.Delete(link);
            System.IO.File.CreateSymbolicLink(link, moved == "out of the app" ? outside : System.IO.Path.Combine(Dir, "two.pem"));

            if (moved == "in the app") { await IsRenewed(server, second); return; }
            for (var i = 0; i < 8; i++)
            {
                await Assert.That(await Shown(server).WaitAsync(System.TimeSpan.FromSeconds(10))).IsEqualTo(first.Print);
                await Task.Delay(300);
            }
            await Assert.That(reported()).Contains(System.IO.Path.GetFileName(outside));
            await Assert.That(Count(reported(), "CertificateNotRenewed")).IsEqualTo(1).Because(reported());
            await Assert.That(Output).IsEmpty().Because("nobody is asked");
        }
        finally { System.IO.File.Delete(outside); }
    }

    // under `add static route "/**"`: the key's address, another way to write it, a link to it, and the key a renewal
    // brought: 404. The key has a name of any file's, so it is known by being the key
    [Test]
    [Arguments("its address")]
    [Arguments("another way to write it")]
    [Arguments("a link to it")]
    [Arguments("after a renewal")]
    public async Task TheServersKey_IsNeverSent(string asked)
    {
        var (first, second) = (new MadeCertificate(), new MadeCertificate());
        Put("certificate.txt", first.Text);
        Put("open.txt", "for anybody");
        Put("one.txt", first.Key);
        var link = System.IO.Path.Combine(Dir, "live.txt");
        System.IO.File.CreateSymbolicLink(link, System.IO.Path.Combine(Dir, "one.txt"));
        System.IO.File.CreateSymbolicLink(System.IO.Path.Combine(Dir, "picture.txt"), System.IO.Path.Combine(Dir, "one.txt"));
        var started = await StartSecure([Static("/**")], file: "certificate.txt", key: "live.txt");
        await Assert.That(started.Success).IsTrue().Because(Why(started));
        var server = (global::app.module.webserver.type.webserver.@this)(await started.Value())!;
        await Assert.That(await Asks("/open.txt")).IsEqualTo(200);

        if (asked == "after a renewal")
        {
            Put("two.txt", second.Key);
            Put("certificate.txt", second.Text);
            System.IO.File.Delete(link);
            System.IO.File.CreateSymbolicLink(link, System.IO.Path.Combine(Dir, "two.txt"));
            // before anybody has connected since, and when the new one is in use
            await Assert.That((await Asked(server, "GET", "/two.txt", header: ["Host: plang.test"])).Text).DoesNotContain("KEY");
            await IsRenewed(server, second);
        }
        foreach (var address in asked switch
        {
            "its address" => new[] { "/one.txt" },
            "another way to write it" => ["/%6Fne.txt", "/ONE.txt", "/./one.txt", "/x/../one.txt", "/one.txt.", "/one.txt%20", "//one.txt", "/one.txt?a=1", "/one.txt/", "/one.txt::$DATA"],
            "a link to it" => ["/live.txt", "/picture.txt"],
            _ => ["/two.txt", "/live.txt"],
        }) await Assert.That(await Asks(address)).IsEqualTo(404).Because(address);

        async Task<int> Asks(string address)
        {
            var raw = await RawSecure(server, $"GET {address} HTTP/1.1", "Host: plang.test", "Connection: close");
            await Assert.That(first.IsIn(raw) || second.IsIn(raw) || raw.Contains("PRIVATE KEY")).IsFalse().Because(address);
            return Status(raw);
        }
    }

    // a key by what its name ends with, whoever's it is
    [Test]
    [Arguments("archive/privkey1.pem")]
    [Arguments("old.KEY")]
    [Arguments("store.pfx")]
    [Arguments("store.p12")]
    [Arguments("Store.P12")]
    public async Task AKeysName_IsNeverSent(string name)
    {
        Put(name, "made up");
        Put(name + ".txt", "for anybody");
        var server = await Serve(Static("/**"));

        await Assert.That((await Get(server, "/" + name)).Status).IsEqualTo(404);
        await Assert.That(await Get(server, $"/{name}.txt")).IsEqualTo((200, "for anybody"));
    }

    private static int Count(string text, string what) => text.Split(what).Length - 1;

    // the print of the certificate a new visitor is shown
    private static async Task<string> Shown(global::app.module.webserver.type.webserver.@this server)
    {
        var (stream, print, _) = await Secure(server.Port.ToInt32());
        await stream.DisposeAsync();
        return print;
    }

    private static async Task IsRenewed(global::app.module.webserver.type.webserver.@this server, MadeCertificate certificate)
    {
        var limit = System.Diagnostics.Stopwatch.StartNew();
        while (await Shown(server) != certificate.Print)
        {
            if (limit.Elapsed > System.TimeSpan.FromSeconds(20)) throw new System.TimeoutException("waited 20 seconds for the new certificate");
            await Task.Delay(100);
        }
    }
}
