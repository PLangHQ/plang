using database = global::app.module.db.code.sqlite.@this;
using Place = global::app.type.item.path.file.place.@this;

namespace PLang.Tests.App.Modules.db;

/// <summary>The gate is asked about what SQLite opens beside a database's file too: one that leads out of the app stops
/// the open, and what is there is left alone. The person is asked, and says no.</summary>
public class SqlGateTests : PLang.Tests.App.Modules.permission.GateFixture
{
    [Test]
    [Arguments("-wal")]
    [Arguments("-shm")]
    [Arguments("-journal")]
    public async Task AFileBesideIt_ThatTheGateRefuses_StopsTheOpen(string suffix)
    {
        var file = At("app", "sub", "shop.sqlite");
        using (var made = new database(await Asked(file), false, User(_sub), new global::app.module.db.code.sqlite.id.@this())) await made.Make(User(_sub));
        System.IO.File.CreateSymbolicLink(file + suffix, At("app", "secret.txt"));
        using var database = new database(await Asked(file), false, User(_sub), new global::app.module.db.code.sqlite.id.@this());

        var refused = await Assert.That(async () => await database.connection.Take(User(_sub))).Throws<global::app.error.AppException>();

        await Assert.That(refused!.Error.Key).IsEqualTo("PermissionDenied");
        await Assert.That(Shown).Contains("secret.txt");
        await Assert.That(await System.IO.File.ReadAllTextAsync(At("app", "secret.txt"))).IsEqualTo(Held);
    }

    private async Task<Place> Asked(string file)
        => (Place)(await Place(_sub, file).Authorize(global::app.type.item.path.verb.write, User(_sub))).Peek();
}
