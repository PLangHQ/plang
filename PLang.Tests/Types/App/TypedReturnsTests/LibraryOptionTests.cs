using app.module.typedreturns;

namespace PLang.Tests.App.TypedReturnsTests;

/// <summary>
/// An action that comes in from a DLL with <c>module.add</c> has its options. This test assembly is the DLL: no app
/// discovers its actions on its own.
/// </summary>
public class LibraryOptionTests
{
    [Test]
    public async Task AnActionFromAnAddedDll_HasItsOptions()
    {
        var assembly = typeof(NoopBuild).Assembly.Location;
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.GetDirectoryName(assembly)!).Testing();
        var context = app.actor.list.User.Context;
        await Assert.That(app.module.Named("typedreturns")).IsNull();

        var added = await new global::app.module.module.Add(context)
        {
            Path = context.Ok<global::app.type.item.path.@this>(
                global::app.type.item.path.@this.Resolve(assembly, context)),
            Namespace = null,
        }.Start();
        await added.IsSuccess();

        var noop = app.module.Named("typedreturns")!["noopbuild"]!;
        await Assert.That(string.Join(",", noop.Property.Select(p => p.Name))).IsEqualTo("Tag");
        await Assert.That(noop.Property["tag"]!.Type.Name).IsEqualTo("text");
        await Assert.That(noop.Property["tag"]!.Nullable).IsTrue();
        await Assert.That(app.module.Named("typedreturns")!["buildordered"]!.Property["Marker"]).IsNotNull();
    }
}
