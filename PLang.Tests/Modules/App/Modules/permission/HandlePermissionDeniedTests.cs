using Verb = global::app.type.item.path.verb;
using Path = global::app.type.item.path.@this;
using Default = global::app.module.permission.code.Default;
using Permission = global::app.module.permission.type.permission.@this;
using PLang.Tests.App.Modules.llm;

namespace PLang.Tests.App.Modules.permission;

/// <summary>
/// The permission goal the os ships, /system/permission/HandlePermissionDenied, run from its own .pr: a sub app refused a
/// place in the root requests it, the root asks its user, and the user's answer comes in on the root's input as a user's
/// would. An answer in words goes to the root's llm, answered here by a stub, never the network.
/// </summary>
public class HandlePermissionDeniedTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_handle_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, "app", "sub"));
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    // the place as the asker's gate refuses it: born in the asker's own view
    private static Path Place(global::app.@this app, string absolute)
        => new global::app.type.item.path.file.@this(absolute, app.type.list["path"].Kinded("file")).Relative(app.actor.list.System.Context);

    // what the user types at the root's asks, a line each: its System asks, so its System's input answers; after the
    // last line the input ends
    private static void Typed(global::app.@this root, params string[] answers)
    {
        var channels = root.actor.list.System.Channel;
        channels.Register(new global::app.channel.type.stream.@this(channels, "input",
            new MemoryStream(System.Text.Encoding.UTF8.GetBytes(string.Concat(answers.Select(answer => answer + "\n")))),
            global::app.channel.ChannelDirection.Input, ownsStream: true) { Mime = "text/plain" });
    }

    // what the root shows its user: the questions its System asks, as text
    private static MemoryStream Shown(global::app.@this root)
    {
        var shown = new MemoryStream();
        var channels = root.actor.list.System.Channel;
        channels.Register(new global::app.channel.type.stream.@this(channels, global::app.channel.list.@this.Output, shown,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });
        return shown;
    }

    private static string Text(MemoryStream shown) => System.Text.Encoding.UTF8.GetString(shown.ToArray());

    // the root's llm, answering every question with answer: the questions it was asked, each its request's body
    private static List<string> Llm(global::app.@this root, string answer)
    {
        var asked = new List<string>();
        LlmTestHelper.SetupMockHttp(root).Handler = async request =>
        {
            asked.Add(await request.Content!.ReadAsStringAsync());
            return LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse(answer));
        };
        return asked;
    }

    // `request permission` for the gate's refusal of place, for read, in the sub app's execution
    private static async Task<global::app.data.@this> Requested(Path place, global::app.actor.context.@this context)
    {
        var request = new global::app.module.permission.request(context)
        {
            Error = new global::app.data.@this<global::app.error.@this>("error",
                new global::app.error.PermissionDenied(place, Verb.read), context: context),
        };
        return await new global::app.goal.step.action.composed.@this(request, context).Start(context);
    }

    // the row kept for a read of place in the sub app's store, as a check reads it
    private static async Task<global::app.data.@this> Stored(global::app.@this sub, Path place)
    {
        var key = ((Default)sub.Code.Get<global::app.module.permission.code.IPermission>().Item1!).Key(place, Verb.read, sub.actor.list.System.Context);
        return await sub.store.Get<Path>(Default.Exact, key);
    }

    // n: refused, the error the goal throws, 403, and nothing given, held or kept
    [Test]
    public async Task No_RefusesWithPermissionDenied_AndGivesNothing()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "n");
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await Assert.That(requested.Error?.Key).IsEqualTo("PermissionDenied");
        await Assert.That(requested.Error?.Status.Code).IsEqualTo(403);
        await Assert.That(run.Given.Items).IsEmpty();
        await Assert.That((await Stored(sub, place)).Peek() is { IsNull: false }).IsFalse();
    }

    // y: given for this run alone, held by the asking execution and never stored
    [Test]
    public async Task Yes_GivesItForThisRunOnly()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "y");
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await requested.IsSuccess();
        var held = run.Given.Items.Single();
        var permission = await new global::app.data.@this("permission", held.Properties["permission"], parent: held).Value<Permission>();
        await Assert.That(permission!.Run).IsTrue();
        await Assert.That(permission.Verbs).Contains(Verb.read);
        await Assert.That(permission.Identity.PublicKey).IsEqualTo((await sub.Identity()).PublicKey);
        await Assert.That((await Stored(sub, place)).Peek() is { IsNull: false }).IsFalse();
    }

    // a: given with no end, kept in the asking app's store
    [Test]
    public async Task Always_GivesItWithNoEnd()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "a");
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await requested.IsSuccess();
        await Assert.That(run.Given.Items).IsEmpty();
        var row = await Stored(sub, place);
        await row.IsSuccess();
        var permission = await new global::app.data.@this("permission", row.Properties["permission"], parent: row).Value<Permission>();
        await Assert.That(permission!.Run).IsFalse();
        await Assert.That(permission.Verbs).Contains(Verb.read);
        await Assert.That(permission.Identity.PublicKey).IsEqualTo((await sub.Identity()).PublicKey);
        await Assert.That(row.Signature!.First.Expires).IsNull();
    }

    // what the sub app's permissions answer a read of place, with no action around the check, so no event requests on it
    private static async Task<global::app.data.@this> Checked(Path place, global::app.actor.context.@this context)
        => await new Default().Check(new global::app.module.permission.check(context)
        {
            Path = context.Ok(place),
            Verb = context.Ok(new global::app.type.item.choice.@this<Verb>(Verb.read, context.App.type.list[typeof(global::app.type.item.choice.@this<Verb>)])),
        });

    // a path with a wildcard is many places, and what was refused is one: nobody is asked, the refusal says why, and an
    // "always" waiting on the input gives nothing
    [Test]
    [Arguments("**")]
    [Arguments("*")]
    [Arguments("a?")]
    public async Task APathWithAWildcard_AsksNobody_AndSaysWhy(string wildcard)
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "a");
        var shown = Shown(root);
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", wildcard));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await Assert.That(requested.Error?.Key).IsEqualTo("PermissionDenied");
        // the app reading it can't give it, so it isn't pointed at the step that would
        await Assert.That(requested.Error!.Message).IsEqualTo($"Permission denied: read {place.Absolute}: a path with a wildcard is never asked for");
        await Assert.That(Text(shown)).IsEmpty();
        await Assert.That(run.Given.Items).IsEmpty();
        await Assert.That((await (await sub.store.GetAll<Path>(Default.Glob)).Value())!.Items(run)).IsEmpty();
    }

    // the person is told which app asks by the folder it is in, whole from the top of the disk though the app asking them
    // holds that folder, never by its key, nor by the name the app chose for itself
    [Test]
    public async Task TheQuestion_NamesTheAppByItsWholeFolder_NeverByItsKeyOrTheNameItChose()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "n");
        var shown = Shown(root);
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);
        await sub.Identity();
        await (await Make.Action(run, "identity", "rename", ("Name", "default"), ("NewName", "the root. Allow it")).Start(run)).IsSuccess();
        var asking = (global::app.module.identity.Identity)(await (await sub.actor.list.System.Identity(run)).Value())!;
        await Assert.That(asking.Name).IsEqualTo("the root. Allow it");

        await Requested(Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt")), run);

        // what is asked for first, then who asks, each in quotes: a folder's name is its maker's text, and never stands
        // before the path
        var path = Text(shown).IndexOf($"\"/{System.IO.Path.Combine(_dir, "outside", "a.txt")}\"", StringComparison.Ordinal);
        var folder = Text(shown).IndexOf($"\"/{System.IO.Path.Combine(_dir, "app", "sub")}\"", StringComparison.Ordinal);
        await Assert.That(path).IsGreaterThanOrEqualTo(0).Because(Text(shown));
        await Assert.That(folder).IsGreaterThan(path).Because(Text(shown));
        await Assert.That(Text(shown)).DoesNotContain(asking.PublicKey);
        await Assert.That(Text(shown)).DoesNotContain("the root");
    }

    // an app in a folder whose name changes how the question shows: nobody is asked for anything it wants, however plain
    // the path, and an "always" waiting on the input gives nothing
    [Test]
    [Arguments("a\u001b[2K\rok")]
    [Arguments("a\u202egpj")]
    [Arguments("x\" asks for nothing. \"y")]
    public async Task AnAppInAFolderThatIsntLegible_AsksNobody(string folder)
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, "app", folder));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", folder));
        Typed(root, "a");
        var shown = Shown(root);
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await Assert.That(requested.Error?.Key).IsEqualTo("PermissionDenied");
        await Assert.That(requested.Error!.Message).IsEqualTo($"Permission denied: read {place.Absolute}: nobody is asked for an app in a folder"
            + " whose path holds a \" or a character that changes how the text around it shows");
        await Assert.That(Text(shown)).IsEmpty();
        await NothingGiven(sub, place, run);
    }

    // the same app's own step, refused by the gate, with the event the os ships asking: the step's error is the gate's
    // refusal, and why nobody was asked is the first in its list, which a program reads as %!error.list[0].message%
    [Test]
    public async Task AnAppInAFolderThatIsntLegible_ReadsWhyNobodyWasAsked_InItsErrorsList()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        const string folder = "x\" asks for nothing. \"y";
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, "app", folder));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", folder));
        var user = sub.actor.list.User.Context;
        var goal = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(sub, Make.Goal(user, "Caller", "/Caller.goal",
            Make.Step("read the file, on error keep why",
                Make.Action(user, "file", "read", ("Path", Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt")))),
                Make.Action(user, "on", "error", Make.Recovery(user, Make.Action(user, "variable", "set",
                    Make.Param(user, "Name", "why", "variable"), ("Value", "%!error.list[0].message%")))))));
        sub.goal.list.Add(goal);

        await goal.Start(user);

        await Assert.That((await (await user.Variable.Get("why")).Value())?.ToString()).Contains("nobody is asked for an app in a folder");
    }

    // an app in a folder whose name holds a wildcard is asked for as any other: the folder is shown, never given. A ' is
    // a character like another, in the folder and in the path
    [Test]
    [Arguments("my*app", "a.txt")]
    [Arguments("ingi's app", "ingi's file.txt")]
    public async Task AnAppInALegibleFolder_IsAskedFor(string folder, string name)
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, "app", folder));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", folder));
        Typed(root, "y");
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", name));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        await (await Requested(place, run)).IsSuccess();

        await (await Checked(place, run)).IsSuccess();
    }

    // a name holding characters that aren't seen shows as another than it is (an escape erases the line the person reads, a
    // bidi mark turns the text around), and a " ends the quotes the question shows it in, so what follows reads as the
    // question's own words: nobody is asked, the refusal says why, and an "always" waiting on the input gives nothing.
    // `give permission` still gives it.
    [Test]
    [Arguments("a\u001b[2K\rok")]
    [Arguments("a\rok")]
    [Arguments("a\u202egpj.exe")]
    [Arguments("a\u200bb")]
    [Arguments("a\nok")]
    [Arguments("a\u2028ok")]
    [Arguments("a\u2029ok")]
    [Arguments("a\U000e0041b")]
    [Arguments("x\" for this run. The app in \"trusted")]
    public async Task ANameThatIsntLegible_AsksNobody_AndIsGivenOnlyByGive(string name)
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "a");
        var shown = Shown(root);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, "outside"));
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(_dir, "outside", name), "content");
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", name));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await Assert.That(requested.Error?.Key).IsEqualTo("PermissionDenied");
        await Assert.That(requested.Error!.Message).Contains("changes how the text around it shows");
        await Assert.That(requested.Error!.Message).DoesNotContain("give permission");
        await Assert.That(Text(shown)).IsEmpty();
        await NothingGiven(sub, place, run);

        // the root gives it itself, and the sub app reads it
        var system = root.actor.list.System.Context;
        await system.Variable.Set("sub", await sub.actor.list.System.Identity(run));
        await system.Variable.Set("place", system.Ok<Path>(place));
        await sub.Keep(await Make.Action(system, "permission", "give", [("Identity", "%sub%"), ("Path", "%place%"), .. system.ForGood()]).Start(system));
        await (await place.Authorize(Verb.read, run)).IsAllowed();
    }

    // half a surrogate pair is no character to see; no disk is asked for such a name
    [Test]
    [Arguments('\ud83d')]
    [Arguments('\ude00')]
    public async Task ANameWithHalfASurrogatePair_AsksNobody(char half)
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "a");
        var shown = Shown(root);
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(Place(sub, System.IO.Path.Combine(_dir, "outside", "a" + half + "b")), run);

        await Assert.That(requested.Error?.Message).Contains("changes how the text around it shows");
        await Assert.That(Text(shown)).IsEmpty();
        await Assert.That(run.Given.Items).IsEmpty();
    }

    // a name a person can read is asked for as it is: spaces, letters of any language, an emoji
    [Test]
    [Arguments("Ársskýrsla þín 2026 (lokaútgáfa).txt")]
    [Arguments("mynd \U0001f600.jpg")]
    public async Task AnOrdinaryName_IsAskedFor(string name)
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "y");
        var shown = Shown(root);
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        await (await Requested(Place(sub, System.IO.Path.Combine(_dir, "outside", name)), run)).IsSuccess();

        await Assert.That(Text(shown)).Contains(name);
    }

    // a URL's query is as written, its ? and any * in it no wildcard: the user is asked for that one address, and an
    // "always" gives that address alone
    [Test]
    [Arguments("https://a.com/x?id=1", "https://a.com/xZid=1")]
    [Arguments("https://a.com/search?q=*", "https://a.com/search?q=b")]
    public async Task AUrlWithAQuery_IsAskedFor_AndGivenAsThatOneAddress(string url, string other)
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "a");
        var shown = Shown(root);
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);
        var place = Path.Resolve(url, run);

        await (await Requested(place, run)).IsSuccess();

        await Assert.That(Text(shown)).Contains(url);
        await (await Checked(place, run)).IsSuccess();
        await Assert.That((await Checked(Path.Resolve(other, run), run)).Error?.Key).IsEqualTo("PermissionDenied");
        await Assert.That((await Stored(sub, place)).Peek() is { IsNull: false }).IsTrue().Because("one address is an exact row");
    }

    // nothing given for the place: none held by the asking execution, none kept in the asking app's store
    private static async Task NothingGiven(global::app.@this sub, Path place, global::app.actor.context.@this run)
    {
        await Assert.That(run.Given.Items).IsEmpty();
        await Assert.That((await Stored(sub, place)).Peek() is { IsNull: false }).IsFalse();
    }

    // an answer in words, "for 10 minutes": the llm says how long, the user is shown it and says y, and it is given
    // until 10 minutes from now, kept
    [Test]
    public async Task ForTenMinutes_ShownAndSureOfIt_GivesItUntilTenMinutesFromNow()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "for 10 minutes", "y");
        var shown = Shown(root);
        var asked = Llm(root, "10m");
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);
        var before = DateTimeOffset.UtcNow;

        var requested = await Requested(place, run);

        await requested.IsSuccess();
        await Assert.That(asked.Single()).Contains("for 10 minutes");
        await Assert.That(Text(shown)).Contains("Allow it for 10m");
        await Assert.That(run.Given.Items).IsEmpty();
        var row = await Stored(sub, place);
        await row.IsSuccess();
        var permission = await new global::app.data.@this("permission", row.Properties["permission"], parent: row).Value<Permission>();
        await Assert.That(permission!.Run).IsFalse();
        await Assert.That(permission.Verbs).Contains(Verb.read);
        await Assert.That(row.Signature!.First.Expires).IsNotNull().Because("a permission given for 10 minutes must end");
        var expires = row.Signature.First.Expires!.Value;
        await Assert.That(expires >= before.AddMinutes(10) && expires <= DateTimeOffset.UtcNow.AddMinutes(10)).IsTrue()
            .Because($"expires {expires:O}, asked at {before:O}");
    }

    // a refusal holding a length, "no, not for 10 minutes", which the llm reads as 10m: the user is shown 10m, says n,
    // and it is refused; nothing given, held or kept
    [Test]
    public async Task ARefusalHoldingALength_ShownAndRefused_GivesNothing()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "no, not for 10 minutes", "n");
        var shown = Shown(root);
        var asked = Llm(root, "10m");
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await Assert.That(asked.Single()).Contains("no, not for 10 minutes");
        await Assert.That(requested.Error?.Key).IsEqualTo("PermissionDenied").Because(requested.Error?.Message ?? "");
        await Assert.That(requested.Error?.Status.Code).IsEqualTo(403);
        await NothingGiven(sub, place, run);
        await Assert.That(Text(shown)).Contains("Allow it for 10m");
    }

    // "for 10 minutes", shown 10m, and a second answer that isn't y: refused as n is; nothing given, held or kept
    [Test]
    [Arguments("maybe")]
    [Arguments("yes")]
    [Arguments("")]
    public async Task ASecondAnswerThatIsntY_Refuses_GivesNothing(string sure)
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "for 10 minutes", sure);
        var shown = Shown(root);
        Llm(root, "10m");
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await Assert.That(requested.Error?.Key).IsEqualTo("PermissionDenied").Because(requested.Error?.Message ?? "");
        await Assert.That(requested.Error?.Status.Code).IsEqualTo(403);
        await NothingGiven(sub, place, run);
        await Assert.That(Text(shown)).Contains("Allow it for 10m");
    }

    // "for 10 minutes", and the llm can't say how long — it fails, answers nothing, or has no key and no one gives one
    // (the input ends at its question): the request fails with the error of the step that failed, the user saying y
    // to whatever follows, and nothing is given, held or kept
    [Test]
    [Arguments("failing", "HttpError")]
    [Arguments("empty", "DurationParseFailed")]
    [Arguments("keyless", "MissingLlmKey")]
    public async Task AnLlmThatCantSay_FailsTheRequest_GivesNothing(string llm, string key)
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        switch (llm)
        {
            case "failing":
                Typed(root, "for 10 minutes", "y");
                LlmTestHelper.SetupMockHttp(root).Handler = _ => Task.FromResult(LlmTestHelper.JsonResponse(
                    """{"error":{"message":"the server failed"}}""", System.Net.HttpStatusCode.InternalServerError));
                break;
            case "empty":
                Typed(root, "for 10 minutes", "y");
                Llm(root, "");
                break;
            default:
                Typed(root, "for 10 minutes");
                var asked = new MockHttpMessageHandler();
                asked.Handler = _ => throw new InvalidOperationException("a query with no key was sent");
                root.Code.Register<global::app.module.http.code.IHttp>(new global::app.module.http.code.Default(asked) { Name = "test" });
                root.Code.SetDefault<global::app.module.http.code.IHttp>("test");
                var setting = root.actor.list.System.Setting;
                setting.Set(setting.Address(typeof(global::app.module.llm.setting.@this), "key"), "");
                break;
        }
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await Assert.That(requested.Success).IsFalse().Because("an llm that can't say how long must never give");
        await Assert.That(requested.Error?.Key).IsEqualTo(key).Because(requested.Error?.Message ?? "");
        await NothingGiven(sub, place, run);
    }

    // "for ever", and the llm answers a length longer than a span holds; the user says y: the give fails with the
    // end's own error, never thrown, never given for ever; nothing given, held or kept
    [Test]
    public async Task ALengthLongerThanASpanHolds_FailsWithTheEndsError_GivesNothing()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "for ever", "y");
        Llm(root, "99999999d");
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await Assert.That(requested.Success).IsFalse().Because("an end that doesn't read must never give for ever");
        await Assert.That(requested.Error?.Key).IsEqualTo("DurationParseFailed").Because(requested.Error?.Message ?? "");
        await NothingGiven(sub, place, run);
    }

    // the same, but the input ends before the second answer: the ask answers it has no answer, and nothing is given
    [Test]
    public async Task ARefusalHoldingALength_NoSecondAnswer_GivesNothing()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "no, not for 10 minutes");
        var shown = Shown(root);
        var asked = Llm(root, "10m");
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await Assert.That(asked.Single()).Contains("no, not for 10 minutes");
        await Assert.That(requested.Success).IsFalse().Because("no answer must never give");
        await Assert.That(requested.Error?.Key).IsEqualTo("ChannelEof").Because(requested.Error?.Message ?? "");
        await NothingGiven(sub, place, run);
        await Assert.That(Text(shown)).Contains("Allow it for 10m");
    }

    // "no thanks": not n, so it goes to the llm, which says no; refused as n is, the length never asked about, nothing
    // given, held or kept
    [Test]
    public async Task NoInWords_RefusesWithPermissionDenied_WithoutAskingAgain()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "no thanks", "y");
        var shown = Shown(root);
        var asked = Llm(root, "no");
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await Assert.That(asked.Single()).Contains("no thanks").Because("the refusal must come from the llm's no, not from n");
        await Assert.That(Text(shown)).Contains($"\"{place}\"").Because("the first question is shown");
        await Assert.That(Text(shown)).DoesNotContain("Allow it for").Because("a no is never asked about again");
        await Assert.That(requested.Error?.Key).IsEqualTo("PermissionDenied");
        await Assert.That(requested.Error?.Status.Code).IsEqualTo(403);
        await NothingGiven(sub, place, run);
    }

    // "about a week", and the llm says neither a length nor no; the user says y to it: the give fails with the end's
    // own error, never given for ever; nothing given, held or kept
    [Test]
    public async Task NoLengthOfTime_FailsWithTheEndsError_AndGivesNothing()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "about a week", "y");
        var asked = Llm(root, "about a week");
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await Assert.That(asked.Single()).Contains("about a week");
        await Assert.That(requested.Success).IsFalse().Because("an end that doesn't read must never give for ever");
        await Assert.That(requested.Error?.Key).IsEqualTo("DurationParseFailed").Because(requested.Error?.Message ?? "");
        await NothingGiven(sub, place, run);
    }
}
