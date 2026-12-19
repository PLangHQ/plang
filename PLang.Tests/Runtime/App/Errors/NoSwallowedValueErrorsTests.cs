namespace PLang.Tests.App.Errors;

// A value that can't be what it claims is an error naming it — never a quiet fallback.
public class NoSwallowedValueErrorsTests
{
    [Test] public async Task AGrepPatternThatIsNotARegex_IsAnInvalidPatternError()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-grep-" + Guid.NewGuid().ToString("N")[..8])).Testing();
        var text = app.actor.list.User.Context.Ok("a(b\nc");
        var thrown = await Assert.That(() => { new global::app.data.code.Default().Grep(text, "a(b"); return Task.CompletedTask; })
            .Throws<global::app.error.AppException>();
        await Assert.That(thrown!.Error.Key).IsEqualTo("InvalidPattern");
    }

    [Test] public async Task AGlobAccessWithRegexCharacters_MatchesThemLiterally()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-glob-" + Guid.NewGuid().ToString("N")[..8])).Testing();
        var context = app.actor.list.System.Context;
        var identity = (global::app.module.identity.Identity)(await (await app.actor.list.System.Identity(context)).Value())!;
        var access = global::app.module.access.type.access.@this.Of(identity, context.File("/a(b/*"),
            new HashSet<global::app.type.item.path.verb> { global::app.type.item.path.verb.read }, false, context);
        await Assert.That(await access.Allows(identity, context.File("/a(b/x"), global::app.type.item.path.verb.read, context)).IsTrue();
    }

    [Test] public async Task APropertyOfTheWrongType_ThrowsInsteadOfReadingAsAbsent()
    {
        var properties = new global::app.data.Properties { ["n"] = "not a number" };
        await Assert.That(async () => await properties.Get<int>("n")).Throws<FormatException>();
        await Assert.That(await properties.Get<int>("missing")).IsEqualTo(0);
    }
}
