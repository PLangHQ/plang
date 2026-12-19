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

    [Test] public async Task AGlobWithRegexCharacters_MatchesThemLiterally()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-glob-" + Guid.NewGuid().ToString("N")[..8])).Testing();
        var context = app.actor.list.System.Context;
        await Assert.That(context.File("/a(b/*").Covers(context.File("/a(b/x"))).IsTrue();
    }

    [Test] public async Task APropertyOfTheWrongType_ThrowsInsteadOfReadingAsAbsent()
    {
        var properties = new global::app.data.Properties { ["n"] = "not a number" };
        await Assert.That(async () => await properties.Get<int>("n")).Throws<FormatException>();
        await Assert.That(await properties.Get<int>("missing")).IsEqualTo(0);
    }
}
