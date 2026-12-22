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

    // what the user types at the root's ask: its System asks, so its System's input answers
    private static void Typed(global::app.@this root, string answer)
    {
        var channels = root.actor.list.System.Channel;
        channels.Register(new global::app.channel.type.stream.@this(channels, "input",
            new MemoryStream(System.Text.Encoding.UTF8.GetBytes(answer + "\n")),
            global::app.channel.ChannelDirection.Input, ownsStream: true) { Mime = "text/plain" });
    }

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
        await Assert.That(row.Signature!.Expires).IsNull();
    }

    // an answer in words, "for 10 minutes": the llm says how long, and it is given until 10 minutes from now, kept
    [Test]
    public async Task ForTenMinutes_GivesItUntilTenMinutesFromNow()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "for 10 minutes");
        var asked = Llm(root, "10m");
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);
        var before = DateTimeOffset.UtcNow;

        var requested = await Requested(place, run);

        await requested.IsSuccess();
        await Assert.That(asked.Single()).Contains("for 10 minutes");
        await Assert.That(run.Given.Items).IsEmpty();
        var row = await Stored(sub, place);
        await row.IsSuccess();
        var permission = await new global::app.data.@this("permission", row.Properties["permission"], parent: row).Value<Permission>();
        await Assert.That(permission!.Run).IsFalse();
        await Assert.That(permission.Verbs).Contains(Verb.read);
        await Assert.That(row.Signature!.Expires).IsNotNull().Because("a permission given for 10 minutes must end");
        var expires = row.Signature.Expires!.Value;
        await Assert.That(expires >= before.AddMinutes(10) && expires <= DateTimeOffset.UtcNow.AddMinutes(10)).IsTrue()
            .Because($"expires {expires:O}, asked at {before:O}");
    }

    // "no thanks": not n, so it goes to the llm, which says no; refused as n is, nothing given, held or kept
    [Test]
    public async Task NoInWords_RefusesWithPermissionDenied_AndGivesNothing()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "no thanks");
        var asked = Llm(root, "no");
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await Assert.That(asked.Single()).Contains("no thanks").Because("the refusal must come from the llm's no, not from n");
        await Assert.That(requested.Error?.Key).IsEqualTo("PermissionDenied");
        await Assert.That(requested.Error?.Status.Code).IsEqualTo(403);
        await Assert.That(run.Given.Items).IsEmpty();
        await Assert.That((await Stored(sub, place)).Peek() is { IsNull: false }).IsFalse();
    }

    // "about a week", and the llm says neither a length nor no: the give fails with the end's own error, never given
    // for ever; nothing given, held or kept
    [Test]
    public async Task NoLengthOfTime_FailsWithTheEndsError_AndGivesNothing()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Typed(root, "about a week");
        var asked = Llm(root, "about a week");
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await Assert.That(asked.Single()).Contains("about a week");
        await Assert.That(requested.Success).IsFalse().Because("an end that doesn't read must never give for ever");
        await Assert.That(requested.Error?.Key).IsEqualTo("DurationParseFailed").Because(requested.Error?.Message ?? "");
        await Assert.That(run.Given.Items).IsEmpty();
        await Assert.That((await Stored(sub, place)).Peek() is { IsNull: false }).IsFalse();
    }
}
