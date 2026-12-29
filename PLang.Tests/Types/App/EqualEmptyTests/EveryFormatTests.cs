using Operator = global::app.data.Operator;

namespace PLang.Tests.App.EqualEmptyTests;

// A file of 0 bytes is empty, whatever format its name says it is. Each format a file can have is a row here: a new one
// fails until it is put in one of the two lists. A program (.pr) has its own case.
public class EveryFormatTests : System.IAsyncDisposable
{
    private readonly string _root = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
        "plang-format-" + System.Guid.NewGuid().ToString("N")[..8]);
    private global::app.@this? _app;

    private global::app.@this App
    {
        get
        {
            if (_app != null) return _app;
            System.IO.Directory.CreateDirectory(_root);
            return _app = global::PLang.Tests.Root.App(_root).Testing();
        }
    }

    private global::app.actor.context.@this Ctx => App.actor.list.User.Context;

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        if (_app != null) await _app.DisposeAsync();
        if (System.IO.Directory.Exists(_root)) System.IO.Directory.Delete(_root, true);
    }

    private static readonly string[] Asked =
    [
        ".jsonl", ".ndjson", ".json", ".plang", ".txt", ".xml", ".md", ".markdown", ".yml", ".yaml", ".ini",
        ".goal", ".llm", ".template", ".liquid", ".formal", ".bin", ".exe", ".dll", ".mp4", ".webm", ".mkv",
        ".mov", ".avi", ".flv", ".mp3", ".wav", ".flac", ".aac", ".ogg", ".m4a", ".zip", ".rar", ".7z",
        ".tar", ".gz", ".bz2", ".xls", ".xlsx", ".ods", ".numbers", ".gsheet", ".doc", ".docx", ".odt",
        ".pages", ".gdoc", ".pdf", ".ppt", ".pptx", ".odp", ".gslides", ".ai", ".eps", ".obj", ".fbx",
        ".stl", ".gltf", ".glb", ".db", ".sqlite", ".mdb", ".sql", ".parquet", ".orc", ".avro", ".h5",
        ".feather", ".arrow", ".srt", ".vtt", ".sub", ".epub", ".mobi", ".azw3", ".ttf", ".otf", ".woff",
        ".woff2", ".msi", ".deb", ".rpm", ".pkg", ".dmg", ".nupkg", ".iso", ".img", ".vhd", ".vmdk",
        ".qcow2", ".ova", ".apk", ".aab", ".ipa", ".xapk", ".crt", ".cer", ".pem", ".der", ".p12", ".pfx",
        ".key", ".conf", ".cfg", ".toml", ".properties", ".env", ".log", ".pt", ".pth", ".pb", ".onnx",
        ".joblib", ".eml", ".msg", ".ics", ".shp", ".geojson", ".kml", ".gpx", ".sha256", ".md5", ".sfv",
       
    ];

    // Waiting for Ingi, as an image with no bytes, code with no characters and a table with no rows do.
    private static readonly string[] Waiting =
    [
        ".csv", ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".tif", ".tiff", ".svg", ".webp", ".heic", ".cs",
        ".js", ".ts", ".py", ".java", ".cpp", ".h", ".html", ".htm", ".css", ".go", ".rb", ".sh", ".bat",
        ".ps1",
    ];

    // A .pr with no bytes is a broken program: asking it is empty gives its own error, never yes or no.
    private const string Program = ".pr";

    [Test]
    public async Task APrOfNoBytes_AskedIsEmpty_AnswersItsOwnError()
    {
        _ = App;
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(_root, "a" + Program), []);
        Data Held() => new("x", new global::app.type.item.file.@this(
            global::app.type.item.path.@this.Resolve("a" + Program, Ctx), Ctx), context: Ctx);
        var read = Held();
        await read.Value();
        await Assert.That(read.Success).IsFalse();

        var answer = await new Operator("isempty").Evaluate(Held(), null, Ctx);

        await Assert.That(answer.Success).IsFalse();
        await Assert.That(answer.Error!.Key).IsEqualTo(read.Error!.Key);
    }

    [Test]
    public async Task EveryFormat_IsInOneOfTheLists()
    {
        var formats = App.type.list.Types.Select(type => type.kind).OfType<global::app.type.kind.empty.@this>()
            .SelectMany(kinds => kinds.Kinds).SelectMany(kind => kind.Extension);
        var missing = formats.Where(extension => !Asked.Contains(extension) && !Waiting.Contains(extension) && extension != Program);
        await Assert.That(string.Join(", ", missing)).IsEqualTo("");
    }

    private async Task<string> AskedIsEmpty(string name)
    {
        _ = App;
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(_root, name), []);
        var file = new global::app.type.item.file.@this(global::app.type.item.path.@this.Resolve(name, Ctx), Ctx);
        var answer = await new Operator("isempty").Evaluate(new Data("x", file, context: Ctx), null, Ctx);
        return answer.Success ? answer.ToBoolean() ? "yes" : "no" : answer.Error!.Key;
    }

    [Test]
    public async Task AFileOfNoBytes_IsEmpty_InEveryFormat()
    {
        var wrong = new System.Collections.Generic.List<string>();
        // the last two are of no known format: a name no format has, and a name with no extension
        foreach (var name in Asked.Select(extension => "a" + extension).Append("a.nobodys").Append("plain"))
        {
            var said = await AskedIsEmpty(name);
            if (said != "yes") wrong.Add($"{name}: {said}");
        }
        await Assert.That(string.Join("; ", wrong)).IsEqualTo("");
    }
}
