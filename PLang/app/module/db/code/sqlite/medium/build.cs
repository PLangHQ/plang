using SQLitePCL;

namespace app.module.db.code.sqlite.medium;

/// <summary>A build's database in memory, which holds no more than a small one does: it is made by the steps of whoever wrote
/// the app, and no row of a program is ever in it.</summary>
internal sealed class build : memory
{
    // the most it may hold, in SQLite's pages of 4 KB: 64 MB
    private const int Most = 16_384;

    internal override async ValueTask<sqlite3> Open(actor.context.@this context)
    {
        var handle = await base.Open(context);
        raw.sqlite3_exec(handle, $"pragma max_page_count={Most}");
        return handle;
    }
}
