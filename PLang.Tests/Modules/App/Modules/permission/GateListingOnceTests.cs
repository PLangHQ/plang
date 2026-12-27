using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.permission;

/// <summary>A listing asks about a place once: a link that leads to a folder under a place a yes opened in the same
/// listing asks nothing, and the folder is listed once, under its own name.</summary>
[ExcludeOn(TUnit.Core.Enums.OS.Windows)]
public class GateListingOnceTests : GateFixture
{
    [Test]
    public async Task ALink_IntoAPlaceAYesOpened_AddsNothing_AndIsNotAskedAbout()
    {
        // tree/link leads outside; in there, near leads to its own neighbour, deep
        System.IO.Directory.CreateDirectory(At("app", "tree"));
        System.IO.Directory.CreateDirectory(At("outside", "deep"));
        System.IO.File.WriteAllText(At("outside", "deep", "far.txt"), "x");
        System.IO.Directory.CreateSymbolicLink(At("outside", "near"), "deep");
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "link"), At("outside"));
        Typed("y", "n", "n");

        var goal = await Load(_root, "Work", Make.Step("list files in /tree, recursive, write to %files%",
            Make.Action(User(_root), "file", "list", ("Path", "/tree"), ("Recursive", true)), Set(_root, "files", "%!data%")));
        await (await goal.Start(User(_root))).IsSuccess();
        var files = (await (await User(_root).Variable.Get("files")).Value())!.ToString();

        await Assert.That(files).Contains("/tree/link/deep/far.txt");
        await Assert.That(files).DoesNotContain("near");
        await Assert.That(Shown.Split("Allow an app to").Length - 1).IsEqualTo(1).Because(Shown);
    }
}
