using System.Net;
using System.Net.Http;
using app.module.http;
using app.module.http.code;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>A place that takes only text takes a dict or a list as its json, a secret the step named in it whole; a single
/// value as it says itself.</summary>
public class ContainerAsTextTests : SensitiveFixture
{
    private sealed class Wire : HttpMessageHandler
    {
        public string? Header { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Header = request.Headers.TryGetValues("X-A", out var values) ? string.Join("|", values) : null;
            Body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") };
        }
    }

    private readonly Wire _wire = new();

    private async Task Ready()
    {
        App.Code.Register<IHttp>(new Default(_wire) { Name = "wire" });
        App.Code.SetDefault<IHttp>("wire");
        await Secret("password");
        await Run("variable.set(Name=%d%, Value={\"a\": 1, \"b\": [\"x\", null]})", "variable.set(Name=%form%, Value={\"p\": %password%})");
    }

    [Test]
    [Arguments("{\"a\": 1}", "{\"a\":1}")]
    [Arguments("[1, 2]", "[1,2]")]
    [Arguments("%d%", "{\"a\":1,\"b\":[\"x\",null]}")]
    [Arguments("{\"p\": %password%}", "{\"p\":\"" + Password + "\"}")]
    [Arguments("true", "True")]
    [Arguments("1.5", "1.5")]
    [Arguments("\"x\"", "x")]
    public async Task AsAHeader(string value, string sent)
    {
        await Ready();

        var result = await Run($"http.request(Url=\"http://api.test/x\", Header={{\"X-A\": {value}}}, Unsigned=true)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(_wire.Header).IsEqualTo(sent);
    }

    [Test]
    public async Task AsAHeader_ASecretInside_Stops_NamingIt()
    {
        await Ready();

        var result = await Run("http.request(Url=\"http://api.test/x\", Header={\"X-A\": %form%}, Unsigned=true)");

        await StopsKeeping(result);
        await Assert.That(result.Error!.Message).Contains("form.p");
        await Assert.That(_wire.Header).IsNull();
    }

    [Test]
    public async Task AsAFormField()
    {
        await Ready();

        var result = await Run("http.request(Url=\"http://api.test/x\", Method=\"POST\", "
            + "Header={\"Content-Type\": \"application/x-www-form-urlencoded\"}, Body={\"f\": %d%}, Unsigned=true)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(WebUtility.UrlDecode(_wire.Body)).IsEqualTo("f={\"a\":1,\"b\":[\"x\",null]}");
    }

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("Parameter=[\"-c\", \"echo $0 $1 > ran.txt\", {\"a\": 1}, [1, 2]]", "{\"a\":1} [1,2]")]
    [Arguments("Parameter=[\"-c\", \"echo $A > ran.txt\"], Environment={\"A\": %d%}", "{\"a\":1,\"b\":[\"x\",null]}")]
    public async Task AsAParameterOrInTheEnvironment(string given, string got)
    {
        await App.GivePrograms();
        await Ready();

        var result = await Run($"terminal.start(App=\"//bin/sh\", {given})");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        var read = await global::app.type.item.path.@this.Resolve("ran.txt", Ctx).Bytes(Ctx);
        await Assert.That(System.Text.Encoding.UTF8.GetString((await read.Value())!.Clr<byte[]>()!).Trim()).IsEqualTo(got);
    }
}
