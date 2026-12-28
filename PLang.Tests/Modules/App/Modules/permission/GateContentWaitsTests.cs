using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.permission;

/// <summary>A file whose content is first read inside a use of it (a write), where the read's permission is a question that
/// waits for its answer: the use is refused, and neither the content nor the file's name is written in its place.</summary>
public class GateContentWaitsTests : GateFixture
{
    [Test]
    [Arguments("kept.plang")]
    [Arguments("kept.json")]
    [Arguments("kept.txt")]
    public async Task ASaveOfAFileOutside_WhoseReadWaits_IsRefused_AndWritesNothing(string name)
    {
        System.IO.File.WriteAllText(At("outside.json"), "{\"held\": \"" + Held + "\"}");
        var user = User(_root);
        // held already: the read that made the reference was allowed
        await user.Variable.Set("form", new global::app.type.item.file.@this(Place(_root, At("outside.json")), user));

        var (result, after) = await Waiting(Make.Action(user, "file", "save",
            ("Path", Place(_root, At("app", name))), ("Value", "%form%")));

        await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied").Because(result.Error?.Message
            ?? (System.IO.File.Exists(At("app", name)) ? "wrote " + System.IO.File.ReadAllText(At("app", name)) : "it went on"));
        await Assert.That(after).IsFalse();
        await Assert.That(System.IO.File.Exists(At("app", name))).IsFalse();
    }
}
