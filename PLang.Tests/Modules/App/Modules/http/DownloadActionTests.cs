using System.Net;
using System.Text;
using app.actor.context;
using app.type.item.variable;
using app.module.http;
using app.module.http.code;
using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Modules.http;

/// <summary>
/// Tests download action with real Default + mock HTTP transport.
/// </summary>
public class DownloadActionTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;
    private MockHttpMessageHandler _handler = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang_test_http_dl_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = global::PLang.Tests.Parent.App(_tempDir).Testing();

        _handler = new MockHttpMessageHandler();
        var provider = new Default(_handler) { Name = "test" };
        _app.Code.Register<IHttp>(provider);
        _app.Code.SetDefault<IHttp>("test");
    }

    [After(Test)]
    public async Task Cleanup()
    {
        try
        {
            await _app.DisposeAsync();
            if (System.IO.Directory.Exists(_tempDir))
                System.IO.Directory.Delete(_tempDir, true);
        }
        catch { /* best effort cleanup */ }
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.System.Context;

    private class MockHttpMessageHandler : System.Net.Http.HttpMessageHandler
    {
        public Func<System.Net.Http.HttpRequestMessage, Task<System.Net.Http.HttpResponseMessage>>? Handler { get; set; }

        protected override Task<System.Net.Http.HttpResponseMessage> SendAsync(
            System.Net.Http.HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Handler != null) return Handler(request);
            return Task.FromResult(new System.Net.Http.HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new System.Net.Http.StringContent("file content", Encoding.UTF8, "text/plain")
            });
        }
    }

    [Test]
    public async Task Download_HappyPath_ReturnsBytes()
    {
        _handler.Handler = _ => Task.FromResult(new System.Net.Http.HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new System.Net.Http.StringContent("downloaded data", Encoding.UTF8, "text/plain")
        });

        var action = new download(Ctx) { Url = (global::app.type.item.text.@this)"https://example.com/file.txt",
            Unsigned = (global::app.type.item.@bool.@this)true
        };

        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        var bytes = ((await result.Value()) as global::app.type.item.binary.@this)?.Value;
        await Assert.That(bytes).IsNotNull();
        await Assert.That(Encoding.UTF8.GetString(bytes!)).IsEqualTo("downloaded data");
    }

    [Test]
    public async Task Download_404_ReturnsHttpError()
    {
        _handler.Handler = _ => Task.FromResult(new System.Net.Http.HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new System.Net.Http.StringContent("Not Found")
        });

        var action = new download(Ctx) { Url = (global::app.type.item.text.@this)"https://example.com/missing.txt",
            Unsigned = (global::app.type.item.@bool.@this)true
        };

        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("HttpError");
        await Assert.That(result.Error!.Status.Code.ToInt32()).IsEqualTo(404);
    }

    // ---- Path and Hash: the body written as it arrives, hashed as it arrives ----

    private static string Sha256(byte[] bytes) => "sha256:" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();

    private async Task<global::app.data.@this> Download(byte[] body, string? to, string? hash, long? max = null, bool progress = false)
    {
        _handler.Handler = _ => Task.FromResult(new System.Net.Http.HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new System.Net.Http.ByteArrayContent(body)
        });
        // an option not given is as the action has it when it is left out
        var left = new download(Ctx);
        var action = new download(Ctx)
        {
            Url = (global::app.type.item.text.@this)"https://example.com/layer",
            Unsigned = (global::app.type.item.@bool.@this)true,
            Path = to == null ? left.Path :Ctx.Ok<global::app.type.item.path.@this>(global::app.type.item.path.@this.Resolve(to, Ctx)),
            Hash = hash == null ? left.Hash :global::app.data.@this<global::app.module.crypto.type.hash.@this>.From(new global::app.data.@this("Hash", hash, context: Ctx)),
            MaxDownloadSize = global::app.type.item.size.@this.Create(max ?? 100 * 1024 * 1024, Ctx),
            OnProgress = progress ? new global::app.data.@this<global::app.goal.step.action.@this>("", global::PLang.Tests.Shared.Make.Call(Ctx, "Progressed"), context: Ctx) : left.OnProgress,
        };
        await action.Attach(null, Ctx);
        return await action.Start();
    }

    private string OnDisk(string plang) => System.IO.Path.Combine(_tempDir, plang.TrimStart('/'));

    // every file in the folder, whatever its name: what a download leaves beside its path has a name of its own choosing
    private string FilesIn(string plang)
        => System.IO.Directory.Exists(OnDisk(plang))
            ? string.Join(", ", System.IO.Directory.GetFiles(OnDisk(plang)).Select(System.IO.Path.GetFileName).Order()) : "";

    [Test]
    public async Task APathAndAMatchingHash_SaveTheBody_AndAnswerThePath()
    {
        var body = Encoding.UTF8.GetBytes("layer bytes");

        var result = await Download(body, "/out/layer.bin", Sha256(body));

        await result.IsSuccess();
        await Assert.That(await result.Value()).IsAssignableTo<global::app.type.item.path.@this>();
        await Assert.That(System.IO.File.ReadAllBytes(OnDisk("/out/layer.bin"))).IsEquivalentTo(body);
        await Assert.That(FilesIn("/out")).IsEqualTo("layer.bin");
    }

    [Test]
    public async Task AMismatchedHash_KeepsNothingAtThePath_AndNamesBothHashes()
    {
        var body = Encoding.UTF8.GetBytes("layer bytes");
        var expected = Sha256(Encoding.UTF8.GetBytes("other bytes"));

        var result = await Download(body, "/out/layer.bin", expected);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("HashMismatch");
        await Assert.That(result.Error.Message).Contains(Sha256(body));
        await Assert.That(result.Error.Message).Contains(expected);
        await Assert.That(FilesIn("/out")).IsEmpty();
    }

    [Test]
    public async Task AHashWithoutAPath_ChecksTheBytes()
    {
        var body = Encoding.UTF8.GetBytes("in memory");

        await (await Download(body, null, Sha256(body))).IsSuccess();
        var refused = await Download(body, null, Sha256(Encoding.UTF8.GetBytes("else")));
        await Assert.That(refused.Error?.Key).IsEqualTo("HashMismatch");
    }

    [Test]
    public async Task ABodyOverItsCap_WithAPath_LeavesNothing()
    {
        var body = new byte[4096];

        var result = await Download(body, "/out/big.bin", null, max: 1000);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("ResponseTooLarge");
        await Assert.That(FilesIn("/out")).IsEmpty();
    }

    [Test]
    public async Task ALargeBodyWithAPath_StreamsToTheFile()
    {
        var body = new byte[8 * 1024 * 1024];
        new Random(7).NextBytes(body);

        var result = await Download(body, "/out/large.bin", Sha256(body), max: 16 * 1024 * 1024);

        await result.IsSuccess();
        await Assert.That(new System.IO.FileInfo(OnDisk("/out/large.bin")).Length).IsEqualTo(body.LongLength);
    }

    // ---- Progress: %progress% as the body comes, and once more when it is done ----

    // The last %progress% the callback was given.
    private async Task<global::app.data.@this> LastProgress()
        => (await Ctx.Variable.Get("progress"))!;

    [Test]
    public async Task AFinalReport_At100_AlwaysArrives()
    {
        var body = new byte[5];

        await (await Download(body, null, null, progress: true)).IsSuccess();
        var last = await LastProgress();

        await last.IsSuccess();
        var progress = (global::app.module.http.type.progress.@this)last.Peek()!;
        await Assert.That(progress.Received!.Value).IsEqualTo(5L);
        await Assert.That(progress.Total!.Value).IsEqualTo(5L);
        await Assert.That(progress.Percent!.ToString()).IsEqualTo("100");
        await Assert.That(progress.Sent).IsNull();
    }

    [Test]
    public async Task OnAMismatch_TheLastReportCarriesHashMismatch()
    {
        var body = Encoding.UTF8.GetBytes("layer bytes");

        await Download(body, "/out/layer.bin", Sha256(Encoding.UTF8.GetBytes("other bytes")), progress: true);
        var last = await LastProgress();

        await last.IsFailure();
        await Assert.That(last.Error!.Key).IsEqualTo("HashMismatch");
        await Assert.That(((global::app.module.http.type.progress.@this)last.Peek()!).Received!.Value).IsEqualTo(body.LongLength);
    }

    [Test]
    public async Task OverItsCap_TheLastReportCarriesResponseTooLarge()
    {
        var result = await Download(new byte[4096], null, null, max: 1000, progress: true);
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("ResponseTooLarge");
        var last = await LastProgress();

        await last.IsFailure();
        await Assert.That(last.Error!.Key).IsEqualTo("ResponseTooLarge");
    }

    // A body that sends some bytes, then breaks — a server closing the connection mid-body.
    private sealed class CutStream : System.IO.Stream
    {
        private bool _sent;
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            await Task.Yield();
            if (_sent) throw new System.IO.IOException("the connection was closed mid-body");
            _sent = true;
            buffer.Span[..10].Fill(1);
            return 10;
        }
        public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => 0; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, System.IO.SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    [Test]
    public async Task ABodyCutShort_TheLastReportCarriesTheFailure()
    {
        _handler.Handler = _ => Task.FromResult(new System.Net.Http.HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new System.Net.Http.StreamContent(new CutStream())
        });
        var action = new download(Ctx)
        {
            Url = (global::app.type.item.text.@this)"https://example.com/layer",
            Unsigned = (global::app.type.item.@bool.@this)true,
            OnProgress = global::PLang.Tests.Shared.Make.Call(Ctx, "Progressed"),
        };
        await action.Attach(null, Ctx);

        var result = await action.Start();
        var last = await LastProgress();

        await result.IsFailure();
        await last.IsFailure();
        await Assert.That(last.Error!.Key).IsEqualTo(result.Error!.Key);
        await Assert.That(last.Error.Message).Contains("closed mid-body");
        await Assert.That(((global::app.module.http.type.progress.@this)last.Peek()!).Received!.Value).IsEqualTo(10L);
    }

    // %progress.received% is a size, written in the standard the asker's setting names: si says 3 kB, iec 2.9 KiB.
    [Test]
    public async Task Received_PrintsInTheSizeSettingsStandard()
    {
        await (await new global::app.type.item.variable.parser.@this("%!app.type.size.setting.standard%", _app.type.list).Variable.Single()
            .Set(Ctx.Ok(Ctx.Text("si")), Ctx)).IsSuccess();

        await Download(new byte[3000], null, null, progress: true);
        var received = await new global::app.type.item.variable.parser.@this("%progress.received%", Ctx.App.type.list).Variable.Single().Start(Ctx);

        await Assert.That(await ((global::app.type.item.size.@this)(await received.Value())!).Text(Ctx)).IsEqualTo("3 kB");
    }
}
