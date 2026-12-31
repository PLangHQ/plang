namespace PLang.Tests.App.Modules.webserver;

/// <summary>What an error tells the visitor, and what it tells the app's error channel.</summary>
public class ErrorTests : ServerFixture
{
    // throw with status 400 is its message. Any other is a number only: the answer holds no goal, file, step, setting or
    // message of ours, and the error channel has all of it under the same number
    [Test]
    [Arguments("throw with status 400")]
    [Arguments("any other error")]
    [Arguments("a missing goal")]
    [Arguments("a step that isn't allowed")]
    public async Task TheVisitorSeesTheThrown_ElseOnlyANumber(string error)
    {
        var outside = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-outside-" + System.Guid.NewGuid().ToString("N") + ".txt");
        var (step, whole) = error switch
        {
            "throw with status 400" => ("error.throw(Message=\"the date is wrong\", Status=400)", "the date is wrong"),
            "any other error" => ("output.write(Data=%made.up%)", "made"),
            "a missing goal" => ("goal.call(Name=\"NoSuchGoal\")", "NoSuchGoal"),
            _ => ($"file.read(Path=\"/{outside}\"); output.write(Data=%!data%)", System.IO.Path.GetFileName(outside)),
        };
        if (error == "a step that isn't allowed") { await Rooted(); await System.IO.File.WriteAllTextAsync(outside, "not yours"); }
        await Saved("Page", step);
        var reported = Reported();
        var server = await Serve(Route("/page", "Page"));

        try
        {
            var (status, body) = await Get(server, "/page");

            if (error == "throw with status 400") await Assert.That((status, body)).IsEqualTo((400, "the date is wrong"));
            else await Assert.That((status, IsNumber(body))).IsEqualTo((500, true)).Because(body);
            await Until(() => reported().Contains(whole), "the error on the channel");
            // what the visitor has finds it
            if (status == 500) await Assert.That(reported()).Contains(body);
        }
        finally { System.IO.File.Delete(outside); }
    }

    // the one who gets the error reads the number the visitor was given, to save it and look it up
    [Test]
    public async Task TheErrorChannelsGoal_ReadsTheVisitorsNumber()
    {
        await Saved("Report", "variable.set(Name=%failure%, Value=%!data%)", "file.save(Path=\"number.txt\", Value=\"%failure.id%\")");
        await Saved("Page", "goal.call(Name=\"NoSuchGoal\")");
        var server = await Serve("channel.set(Name=\"error\", Goal=goal.call(Name=\"Report\"))", Route("/page", "Page"));

        var (_, number) = await Get(server, "/page");

        await Until(() => IsThere("number.txt") && new System.IO.FileInfo(System.IO.Path.Combine(Dir, "number.txt")).Length > 0, "the error channel's goal");
        await Assert.That(await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "number.txt"))).IsEqualTo(number);
    }

    // an error after the first write out: the answer ends there, and the channel has the error
    [Test]
    public async Task AnErrorAfterAWrite_EndsTheAnswer_AndIsOnTheChannel()
    {
        await Saved("Page", "output.write(Data=\"begun\")", "error.throw(Message=\"made-up-reason\", Status=400)", "output.write(Data=\"more\")");
        var reported = Reported();
        var server = await Serve(Route("/page", "Page"));

        await Assert.That(await Get(server, "/page")).IsEqualTo((200, "begun"));
        await Until(() => reported().Contains("made-up-reason"), "the error on the channel");
    }

    // before request: the page's goal doesn't run. after request: the answer is as it was. Both are on the channel
    [Test]
    [Arguments("before")]
    [Arguments("after")]
    public async Task AnErrorInARequestEvent(string when)
    {
        await Saved("Fails", "error.throw(Message=\"made-up-reason\", Status=403)");
        await Saved("Page", "file.save(Path=\"ran.txt\", Value=\"ran\")", "output.write(Data=\"page\")");
        var reported = Reported();
        var server = await Serve(Route("/page", "Page"), On(when, "Fails"));

        await Assert.That(await Get(server, "/page")).IsEqualTo(when == "before" ? (403, "made-up-reason") : (200, "page"));
        await Assert.That(IsThere("ran.txt")).IsEqualTo(when == "after");
        await Until(() => reported().Contains("made-up-reason"), "the error on the channel");
    }

    // an error channel whose own goal fails: the next request is answered
    [Test]
    public async Task AFailingErrorChannel_DoesNotStopTheServer()
    {
        await Saved("Report", "file.append(Path=\"told.txt\", Value=\"x\")", "error.throw(Message=\"the report failed\")");
        await Saved("Page", "goal.call(Name=\"NoSuchGoal\")");
        await Saved("Fine", "output.write(Data=\"fine\")");
        var server = await Serve("channel.set(Name=\"error\", Goal=goal.call(Name=\"Report\"))", Route("/page", "Page"), Route("/fine", "Fine"));

        await Assert.That((await Get(server, "/page")).Status).IsEqualTo(500);
        await Until(() => IsThere("told.txt"), "the error channel's goal");
        await Assert.That(await Get(server, "/fine")).IsEqualTo((200, "fine"));
        await Assert.That((await Get(server, "/page")).Status).IsEqualTo(500);
    }

    // an event after a step returns out of the page's goal: the error of a step that failed is on the channel all the same,
    // and one the step ignored isn't
    [Test]
    [Arguments("", true)]
    [Arguments("; on.error(Ignore=true)", false)]
    public async Task AFailedStep_IsOnTheChannel_WhenAnEventAfterItReturnsOut(string clause, bool isTold)
    {
        await Saved("Out", "goal.return(Level=1)");
        await Saved("Page", "file.read(Path=\"nothing.txt\")" + clause, "output.write(Data=\"page\")");
        var reported = Reported();
        var server = await Serve(Route("/page", "Page"), "on.event(Event=%!app.module.file.read.on.start%, When=after, Action=goal.call(Name=\"Out\"))");

        await Assert.That(await Get(server, "/page")).IsEqualTo((200, ""));
        await Assert.That(reported().Contains("nothing.txt")).IsEqualTo(isTold).Because(reported());
    }
}
