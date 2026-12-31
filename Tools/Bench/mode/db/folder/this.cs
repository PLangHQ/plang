namespace Bench.mode.db.folder;

/// <summary>A folder of its own under the bench's <c>results/</c>, on the disk the repo is on (a full save waits for that
/// disk; a memory filesystem would not), gone when disposed.</summary>
internal sealed class @this : IDisposable
{
    internal string Path { get; } = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory,
        "../../../results", "db-"+ Guid.NewGuid().ToString("N")[..8]));

    internal @this() => System.IO.Directory.CreateDirectory(Path);

    internal string At(string file) => System.IO.Path.Combine(Path, file);

    public void Dispose() => System.IO.Directory.Delete(Path, true);
}
