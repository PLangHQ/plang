namespace PLang.Tests.App.Modules.webserver;

/// <summary>One address, however it is written: the route, the event and the goal all ask the same path.</summary>
public class AddressTests : ServerFixture
{
    // each written to the socket as it stands: with `before request to /order/**` bound, the event runs, or the answer
    // is a 400. Never the goal without the event
    [Test]
    [Arguments("/order//5")]
    [Arguments("/ORDER/5")]
    [Arguments("/order/5/")]
    [Arguments("/order%2F5")]
    [Arguments("/x/../order/5")]
    [Arguments("/order/%35")]
    public async Task AnAddressUnderAGuardedFolder_RunsTheEvent_OrIsA400(string written)
    {
        await Saved("Guard", "output.write(Data=\"guarded, \")");
        await Saved("Page", "output.write(Data=\"page\")");
        var server = await Serve(Route("/order/%id%", "Page"), On("before", "Guard", "/order/**"));

        var raw = await RawGet(server, written);

        if (Status(raw) == 400) await Assert.That(raw).DoesNotContain("page");
        else await Assert.That((Status(raw), raw.Contains("guarded, "), raw.Contains("page"))).IsEqualTo((200, true, true)).Because(raw);
    }

    // written to the socket as it stands: 400, and no request app is made
    [Test]
    [Arguments("/%00")]
    [Arguments("/%zz")]
    [Arguments("/..")]
    [Arguments("/a\\b")]
    [Arguments("/%EF%BF%BE")]
    public async Task AnAddressThatCantBeOnePath_IsA400_NoAppMade(string written)
    {
        await Saved("Any", "output.write(Data=\"ran\")");
        var server = await Serve(Route("/", "Any"), Route("/%any%", "Any"));

        var raw = await RawGet(server, written);
        await Assert.That(Status(raw)).IsEqualTo(400).Because(raw);
        await Assert.That(raw).DoesNotContain("ran");

        var answer = await Asked(server, "GET", written);
        await Assert.That(answer.Status).IsEqualTo(400);
        await Assert.That(answer.Text).IsEmpty();
        await Assert.That(await MakesAnApp(server, "GET", written)).IsFalse();
        // one that can be a path does make one, so the no above says something
        await Assert.That(await MakesAnApp(server, "GET", "/ab")).IsTrue();
    }

    [Test]
    [Arguments("/order", true)]
    [Arguments("/order/", true)]
    [Arguments("/ORDER/x", true)]
    [Arguments("/orders", false)]
    public async Task APatternCoversTheFolderItNames_WhateverTheCase(string address, bool runs)
    {
        await Saved("Guard", "output.write(Data=\"guarded, \")");
        await Saved("Page", "output.write(Data=\"page\")");
        var server = await Serve(Route("/order", "Page"), Route("/order/%id%", "Page"), Route("/orders", "Page"), On("before", "Guard", "/order/**"));

        await Assert.That(await Get(server, address)).IsEqualTo((200, runs ? "guarded, page" : "page"));
    }

    // /product/new, /product/%id%(number) and /product/%name%: /product/new is the first's, /product/5 the second's,
    // /product/abc the third's
    [Test]
    [Arguments("new id name")]
    [Arguments("new name id")]
    [Arguments("id new name")]
    [Arguments("id name new")]
    [Arguments("name new id")]
    [Arguments("name id new")]
    public async Task TheMostExactRouteWins_InWhateverOrderTheyWereAdded(string order)
    {
        await Saved("New", "output.write(Data=\"new\")");
        await Saved("Id", "output.write(Data=\"id %id%\")");
        await Saved("Name", "output.write(Data=\"name %name%\")");
        var server = await Serve(order.Split(' ').Select(which => which switch
        {
            "new" => Route("/product/new", "New"),
            "id" => Route("/product/%id%(number)", "Id"),
            _ => Route("/product/%name%", "Name"),
        }).ToArray());

        await Assert.That(await Get(server, "/product/new")).IsEqualTo((200, "new"));
        await Assert.That(await Get(server, "/product/5")).IsEqualTo((200, "id 5"));
        await Assert.That(await Get(server, "/product/abc")).IsEqualTo((200, "name abc"));
    }

    // the same address and method replaces the route; the same address with another method stands beside it
    [Test]
    public async Task TheSameAddressAndMethod_Replaces_AnotherMethodStandsBeside()
    {
        await Saved("First", "output.write(Data=\"first\")");
        await Saved("Second", "output.write(Data=\"second\")");
        await Saved("Posted", "output.write(Data=\"posted\")");
        var server = await Serve(Route("/one", "First"), Route("/one", "Posted", ", Method=POST, Unsigned=true"), Route("/one", "Second"));

        await Assert.That(await Get(server, "/one")).IsEqualTo((200, "second"));
        using var posted = await Client.PostAsync(Url(server, "/one"), new StringContent(""));
        await Assert.That(await posted.Content.ReadAsStringAsync()).IsEqualTo("posted");
    }

    // `add route` refuses, and the error names the value
    [Test]
    [Arguments("/u/%Identity%", "Identity")]
    [Arguments("/u/%MyIdentity%", "MyIdentity")]
    [Arguments("/u/%!user%", "!user")]
    [Arguments("/u/%!x%", "!x")]
    [Arguments("/u/%a.b%", "a.b")]
    [Arguments("/u/%a[0]%", "a[0]")]
    [Arguments("/u/%id%/%id%", "id")]
    public async Task AValueWithoutAPlainNameOfItsOwn_IsRefused(string address, string named)
    {
        await Saved("Page", "output.write(Data=\"ran\")");
        await Ctx.Variable.Set("server", await Serve(Route("/", "Page")));

        var added = await Run(Route(address, "Page", ", Webserver=%server%"));

        await Assert.That(added.Success).IsFalse();
        await Assert.That(added.Error!.Key).IsEqualTo("AddressRefused").Because(added.Error.Message);
        await Assert.That(added.Error.Message).Contains($"'{named}'");
    }

    // a variable that holds "/one": the route answers at /one
    [Test]
    public async Task AnAddressFromAVariable_IsWhatItHolds()
    {
        await Saved("Page", "output.write(Data=\"one\")");
        var server = await Serve("variable.set(Name=%address%, Value=\"/one\")", "route.add(Path=%address%, Goal=goal.call(Name=\"Page\"))");

        await Assert.That(await Get(server, "/one")).IsEqualTo((200, "one"));
        await Assert.That((await Get(server, "/other")).Status).IsEqualTo(404);
    }

    // a variable never set: the step's own missing-variable error, naming it
    [Test]
    public async Task AnAddressFromAVariableNeverSet_IsTheStepsMissingVariable()
    {
        await Saved("Page", "output.write(Data=\"one\")");
        await Saved("Configure", "route.add(Path=%address%, Goal=goal.call(Name=\"Page\"))");

        await Stops(await Run("webserver.start(Port=0, OnStart=goal.call(Name=\"Configure\"))"), "%address%");
    }

    // a variable that holds "one": refused, the message says an address begins with /
    [Test]
    public async Task AnAddressThatDoesNotBeginWithASlash_IsRefused()
    {
        await Saved("Page", "output.write(Data=\"one\")");
        await Saved("Configure", "variable.set(Name=%address%, Value=\"one\")", "route.add(Path=%address%, Goal=goal.call(Name=\"Page\"))");

        var started = await Run("webserver.start(Port=0, OnStart=goal.call(Name=\"Configure\"))");

        await Assert.That(started.Success).IsFalse();
        await Assert.That(started.Error!.Message).Contains("begins with /").And.Contains("'one'");
    }

    // add static route ["/a", %extra%]: both addresses answer
    [Test]
    public async Task AListOfAddresses_TakesOneFromAVariable()
    {
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(Dir, "a"), "file a");
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(Dir, "b"), "file b");
        var server = await Serve("variable.set(Name=%extra%, Value=\"/b\")", "route.static(Path=[\"/a\", %extra%])");

        await Assert.That(await Get(server, "/a")).IsEqualTo((200, "file a"));
        await Assert.That(await Get(server, "/b")).IsEqualTo((200, "file b"));
    }

    [Test]
    [Arguments("5", 200, "5")]
    [Arguments("-5", 200, "-5")]
    [Arguments("5.5", 200, "5.5")]
    [Arguments("9999999999999999999999999999999999999999", 404, "")]
    public async Task ANumberInThePath_IsANumber_OrA404(string value, int status, string given)
    {
        await Saved("Page", "file.save(Path=\"ran.txt\", Value=\"ran\")", "math.add(A=%id%, B=1); variable.set(Name=%next%, Value=%!data%)",
            "output.write(Data=\"%id% %next%\")");
        var server = await Serve(Route("/n/%id%(number)", "Page"));

        // one more than it, which only a number has
        var next = status == 200 ? decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture) + 1 : 0;
        await Assert.That(await Get(server, "/n/" + value)).IsEqualTo(status == 200
            ? (200, $"{given} {next.ToString(System.Globalization.CultureInfo.InvariantCulture)}") : (status, ""));
        await Assert.That(IsThere("ran.txt")).IsEqualTo(status == 200);
    }

    // /u/caf%C3%A9 gives %name% as café
    [Test]
    public async Task ATextInThePath_IsDecoded()
    {
        await Saved("Page", "output.write(Data=%name%)");
        var server = await Serve(Route("/u/%name%", "Page"));

        await Assert.That(await Get(server, "/u/caf%C3%A9")).IsEqualTo((200, "café"));
        // what a visitor writes is a text, never a variable of the app's
        await Assert.That(await Get(server, "/u/%25MyIdentity%25")).IsEqualTo((200, "%MyIdentity%"));
    }

    // on a real port: 100 requests run while routes are added and removed; each is answered by the routes as they were
    // before or after a change, and none errors
    [Test]
    public async Task RoutesChangedWhileRequestsRun_NoRequestErrors()
    {
        await Saved("Steady", "output.write(Data=\"steady\")");
        await Saved("Winter", "output.write(Data=\"winter\")");
        await Ctx.Variable.Set("server", await Serve(Route("/steady", "Steady")));
        var server = (global::app.module.webserver.type.webserver.@this)(await (await Ctx.Variable.Get("server")).Value())!;
        var change = await Goal("Change", Route("/winter", "Winter", ", Webserver=%server%"), "route.remove(Path=\"/winter\", Webserver=%server%)");

        var asked = Task.WhenAll(Enumerable.Range(0, 100).Select(i => Get(server, i % 2 == 0 ? "/steady" : "/winter")));
        do
        {
            var changed = await change.Start(Ctx);
            await Assert.That(changed.Success).IsTrue().Because(Why(changed));
        } while (!asked.IsCompleted);

        var answers = await asked;
        for (var i = 0; i < answers.Length; i++)
            if (i % 2 == 0) await Assert.That(answers[i]).IsEqualTo((200, "steady"));
            else await Assert.That(answers[i] is (200, "winter") or (404, "")).IsTrue().Because($"{answers[i]}");
    }

    // the same folder however the pattern is written; one that covers no address is refused as the server is set up
    [Test]
    [Arguments("/order/**", true)]
    [Arguments("/Order//**", true)]
    [Arguments("/./order/**", true)]
    [Arguments("order/**", false)]
    [Arguments("/x/../order/**", false)]
    public async Task APattern_IsSettledAsAnAddressIs(string pattern, bool covers)
    {
        await Saved("Guard", "output.write(Data=\"guarded, \")");
        await Saved("Page", "output.write(Data=\"page\")");
        await Saved("Configure", Route("/order/%id%", "Page"), On("before", "Guard", pattern));

        var started = await Run("webserver.start(Port=0, OnStart=goal.call(Name=\"Configure\"))");

        await Assert.That(started.Success).IsEqualTo(covers).Because(Why(started));
        if (covers) await Assert.That(await Get((global::app.module.webserver.type.webserver.@this)(await started.Value())!, "/order/5")).IsEqualTo((200, "guarded, page"));
        else await Assert.That(started.Error!.Key).IsEqualTo("PatternRefused");
    }

    // a %user% in the address is set first: what the event before the request sets stands, for the goal to trust
    [Test]
    public async Task AValueInTheAddress_NeverStandsOverWhatTheEventSets()
    {
        await Saved("LoadUser", "output.write(Data=\"was %user%, \")", "variable.set(Name=%user%, Value=\"loaded\")");
        await Saved("Page", "output.write(Data=\"is %user%\")");
        var server = await Serve(Route("/u/%user%", "Page"), On("before", "LoadUser"));

        await Assert.That(await Get(server, "/u/admin")).IsEqualTo((200, "was admin, is loaded"));
    }

    // what stands after the ?: a name sent twice is a list, one not sent is empty, and none is a variable's name
    [Test]
    [Arguments("?from=5", "[5][]")]
    [Arguments("", "[][]")]
    [Arguments("?FROM=a%20b&to=%25MyIdentity%25", "[a b][%MyIdentity%]")]
    public async Task TheQuery_IsReadByItsNames_AndOneNotSentIsEmpty(string query, string read)
    {
        await Saved("Page", "output.write(Data=\"[%!user.path.query.from%][%!user.path.query.to%]\")");
        var server = await Serve(Route("/list", "Page"));

        await Assert.That(await Get(server, "/list" + query)).IsEqualTo((200, read));
    }

    // a query that can't be read is the visitor's, by whichever name a goal asks for it, and however often
    [Test]
    [Arguments("%!user.data.from%", "?%40schema=1&from=2")]
    [Arguments("%!user.path.query.from%", "?%40schema=1&from=2")]
    [Arguments("%!user.data.from%", "too many")]
    [Arguments("%!user.path.query.from%", "too many")]
    public async Task AQueryThatCantBeRead_IsA400_ByEitherName(string name, string query)
    {
        await Saved("Page", $"output.write(Data=\"{name}\")");
        await Saved("Again", $"variable.set(Name=%from%, Value=\"{name}\"); on.error(Ignore=true)", $"output.write(Data=\"{name}\")");
        var server = await Serve(Route("/list", "Page"), Route("/again", "Again"));
        if (query == "too many") query = "?" + string.Join('&', Enumerable.Range(0, 1025).Select(i => $"a{i}=1"));

        foreach (var path in new[] { "/list", "/again" })
        {
            var (status, body) = await Get(server, path + query);
            await Assert.That((status, IsNumber(body))).IsEqualTo((400, true)).Because(body);
        }
    }
}
