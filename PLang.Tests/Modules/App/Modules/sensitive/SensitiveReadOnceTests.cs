using HttpTestServer = PLang.Tests.App.Types.PathTests.Http.HttpTestServer;
using System.Net;
using System.Net.Http;
using app.module.http;
using app.module.http.code;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>
/// What a send judged is what it writes: a variable that answers something else the next time it is read can't put a value
/// that holds a secret in the place of the one that was judged. <c>%once%</c> answers a value with no secret a number of
/// times and one that holds the password after, so whichever read the change falls between, nothing goes in clear.
/// </summary>
public class SensitiveReadOnceTests : SensitiveFixture
{
    private sealed class Wire : HttpMessageHandler
    {
        public string Sent { get; set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Sent += request.RequestUri + "\n" + request.Headers + (request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken));
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") };
        }
    }

    private const string Marker = "ran.txt";
    private readonly Wire _wire = new();

    // each step is run with the change after every one of these many reads
    private const int Reads = 8;

    private bool _isListening;

    // the value %once% answers for so many reads, and the one it answers after
    private async Task Changing(object first, object then, int reads)
    {
        await Secret("password");
        var read = 0;
        await Ctx.Variable.Set(new global::app.data.DynamicData("once",
            asker => new global::app.data.@this("once", ++read <= reads ? first : then, context: asker), Ctx));
        if (_isListening) return;
        _isListening = true;
        App.Code.Register<IHttp>(new Default(_wire) { Name = "wire" });
        App.Code.SetDefault<IHttp>("wire");
    }

    private global::app.type.item.dict.@this Form(object code)
        => new global::app.type.item.dict.@this(App.type.list[typeof(global::app.type.item.dict.@this)]).Set("CODE", code);

    private Task ChangingForm(int reads) => Changing(Form("4711"), Form(Sensitive(Password)), reads);

    private async Task<string> File(string name)
    {
        var read = await global::app.type.item.path.@this.Resolve(name, Ctx).Bytes(Ctx);
        return read.Success ? System.Text.Encoding.UTF8.GetString((await read.Value())!.Clr<byte[]>()!) : "";
    }

    [Test]
    [Arguments("application/plang", "%once%")]
    [Arguments("application/json", "%once%")]
    [Arguments("application/jsonl", "%once%")]
    [Arguments("text/plain", "%once%")]
    [Arguments("application/plang", "{\"data\": %once%}")]
    [Arguments("application/json", "[%once%, %password%]")]
    public async Task AFormat_WritesWhatWasJudged(string mime, string value)
        => await EachRead(ChangingForm, () => Encoded(mime, value), "SecretInside");

    // the variable answers another value by the time it is written
    [Test]
    [Arguments("application/plang", "%x%")]
    [Arguments("application/json", "%x%")]
    [Arguments("application/jsonl", "%x%")]
    [Arguments("text/plain", "%x%")]
    [Arguments("application/json", "{\"data\": %x%}")]
    [Arguments("text/plain", "\"it is %x%\"")]
    [Arguments("application/octet-stream", "\"it is %x%\"")]
    public async Task ChangedAfterItWasJudged_WhatWasJudgedIsWritten(string mime, string value)
    {
        await Secret("password");
        await Run("variable.set(Name=%x%, Value=\"4711\")");
        var action = await Ctx.Action($"output.write(Data={value})");
        var (judged, view) = await global::app.View.Send.Judge(action["Data"]!.Data(Ctx), Ctx);
        await Run("variable.set(Name=%x%, Value=%password%)");
        using var stream = new MemoryStream();

        await (await App.type.list.Mime(mime).Encode(stream, judged, Ctx, view)).IsSuccess();

        await Assert.That(System.Text.Encoding.UTF8.GetString(stream.ToArray())).Contains("4711");
    }

    [Test]
    public async Task BinaryContent_IsWhatWasJudged()
        => await EachRead(reads => Changing("4711", Form(Sensitive(Password)), reads), () => Encoded("application/octet-stream", "%once%"));

    private async Task<(global::app.data.@this Answer, string Sent)> Encoded(string mime, string value)
    {
        var action = await Ctx.Action($"output.write(Data={value})");
        using var stream = new MemoryStream();
        var answer = await App.type.list.Mime(mime).Encode(stream, action["Data"]!.Data(Ctx), Ctx, global::app.View.Send);
        return (answer, System.Text.Encoding.UTF8.GetString(stream.ToArray()));
    }

    // With the change after no read, one, two and so on: what was sent is the value with no secret, or the step stopped and
    // nothing was. Both happen, so the change did fall on each side of what was judged.
    private async Task EachRead(Func<int, Task> changing, Func<Task<(global::app.data.@this Answer, string Sent)>> sends, string? key = null)
    {
        int went = 0, stopped = 0;
        for (var reads = 0; reads <= Reads; reads++)
        {
            await changing(reads);
            var (answer, sent) = await sends();
            await Keeps(answer, Password);
            // a list that names the password too sends it for that
            if (!answer.Success)
            {
                stopped++;
                await Assert.That(sent).DoesNotContain(Password).Because($"the change after {reads} reads");
                if (key != null) await Assert.That(answer.Error!.Key).IsEqualTo(key);
                continue;
            }
            went++;
            await Assert.That(sent).Contains("4711").Because($"the change after {reads} reads");
            await Assert.That(sent).DoesNotContain("CODE\":\"" + Password).Because($"the change after {reads} reads");
        }
        await Assert.That(went).IsGreaterThan(0);
        await Assert.That(stopped).IsGreaterThan(0);
    }

    // a send never lets out a secret it didn't judge: what comes of the first read goes, or the step stops
    [Test]
    [Arguments("http.request(Url=\"http://api.test/x\", Method=\"POST\", Body=%once%, Unsigned=true)")]
    [Arguments("http.request(Url=\"http://api.test/x\", Method=\"POST\", Body={\"data\": %once%}, Unsigned=true)")]
    [Arguments("http.request(Url=\"http://api.test/x\", Method=\"POST\", Header={\"Content-Type\": \"application/x-www-form-urlencoded\"}, Body=%once%, Unsigned=true)")]
    [Arguments("http.request(Url=\"http://api.test/x\", Header=%once%, Unsigned=true)")]
    [Arguments("http.request(Url=\"http://api.test/x\", DefaultHeaders=%once%, Unsigned=true)")]
    [Arguments("http.upload(Url=\"http://api.test/x\", Content=%once%, Unsigned=true)")]
    [Arguments("http.upload(Url=\"http://api.test/x\", Content=%once%, As=\"Text\", Unsigned=true)")]
    public async Task ARequest_NeverSendsWhatItDidNotJudge(string step)
        => await EachRead(ChangingForm, () => Asked(step));

    private async Task<(global::app.data.@this Answer, string Sent)> Asked(string step)
    {
        _wire.Sent = "";
        return (await Run(step), _wire.Sent);
    }

    [Test]
    [Arguments("out.json", "%once%")]
    [Arguments("out.txt", "%once%")]
    [Arguments("out.json", "{\"data\": %once%}")]
    public async Task AFile_NeverHoldsWhatWasNotJudged(string file, string value)
        => await EachRead(ChangingForm, () => Landed($"file.save(Path=\"{file}\", Value={value})", file));

    private async Task<(global::app.data.@this Answer, string Sent)> Landed(string step, string file)
    {
        await global::app.type.item.path.@this.Resolve(file, Ctx).WriteText("", Ctx);
        return (await Run(step), await File(file));
    }

    [Test]
    public async Task AUrlSaved_NeverGetsWhatWasNotJudged()
    {
        using var server = new HttpTestServer();
        var url = server.NewResourceUrl();
        App.TestIdentity();
        await App.Give(global::app.type.item.path.@this.Resolve(url, Ctx), global::app.type.item.path.verb.read, global::app.type.item.path.verb.write);
        using var client = new HttpClient();

        await EachRead(ChangingForm, async () =>
        {
            await client.PutAsync(url, new StringContent(""));
            return (await Run($"file.save(Path=\"{url}\", Value=%once%)"), await client.GetStringAsync(url));
        });
    }

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("terminal.start(App=\"//bin/sh\", Parameter=[\"-c\", \"cat > ran.txt\"], Input=%once%)")]
    [Arguments("terminal.start(App=\"//bin/sh\", Parameter=[\"-c\", \"echo $CODE > ran.txt\"], Environment=%once%)")]
    public async Task AProgram_NeverGetsWhatWasNotJudged(string step)
    {
        await App.GivePrograms();
        await EachRead(ChangingForm, () => Landed(step, Marker));
    }

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task AProgramsParameters_NeverHoldWhatWasNotJudged()
    {
        await App.GivePrograms();
        var type = App.type.list[typeof(global::app.type.item.list.@this)];
        global::app.type.item.list.@this Line(object code) => new(new List<object?> { "-c", "echo $0 > " + Marker, code }, type);
        await EachRead(reads => Changing(Line("4711"), Line(Form(Sensitive(Password))), reads),
            () => Landed("terminal.start(App=\"//bin/sh\", Parameter=%once%)", Marker));
    }

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    public async Task ALineToARunningProgram_NeverHoldsWhatWasNotJudged()
    {
        await App.GivePrograms();
        await EachRead(ChangingForm, async () =>
        {
            await global::app.type.item.path.@this.Resolve(Marker, Ctx).WriteText("", Ctx);
            await (await Run("terminal.open(App=\"//bin/sh\", Parameter=[\"-c\", \"read line; echo $line > ran.txt\"])",
                "variable.set(Name=%program%, Value=%!data%)")).IsSuccess();
            var sent = await Run("terminal.send(Data=%once%, Process=%program%)");
            await Run(sent.Success ? "terminal.wait(Process=%program%)" : "terminal.stop(Process=%program%)");
            return (sent, await File(Marker));
        });
    }

    // which of the two a send reads is chance: none of 200 lets the password out
    [Test]
    [Arguments("application/plang")]
    [Arguments("application/json")]
    [Arguments("application/jsonl")]
    [Arguments("text/plain")]
    public async Task ARandomOneOfTwo_NeverGoesInClear(string mime)
    {
        await Secret("password");
        await Run("variable.set(Name=%forms%, Value=[{\"code\": \"4711\"}, {\"code\": %password%}])");
        var action = await Ctx.Action("output.write(Data={\"data\": %forms.random%})");
        int went = 0, stopped = 0;

        for (var send = 0; send < 200; send++)
        {
            using var stream = new MemoryStream();
            var answer = await App.type.list.Mime(mime).Encode(stream, action["Data"]!.Data(Ctx), Ctx, global::app.View.Send);
            var sent = System.Text.Encoding.UTF8.GetString(stream.ToArray());
            await Assert.That(sent).DoesNotContain(Password);
            if (answer.Success) went++;
            else
            {
                stopped++;
                await Assert.That(sent).IsEmpty();
                await Assert.That(answer.Error!.Key).IsEqualTo("SecretInside");
            }
        }

        await Assert.That(went).IsGreaterThan(0);
        await Assert.That(stopped).IsGreaterThan(0);
    }

    // The members a type shows are kept by view, for good. A record plang built is written by them, so a view made for one
    // send must not be the one they are kept by; what arrives is held to its signature in the same view every time.
    [Test]
    public async Task ASendOfARecord_LeavesNothingOfItsViewBehind()
    {
        var identity = Ctx.Ok(await (await App.actor.list.System.Identity(Ctx)).Value());
        var view = await Written(identity);

        for (var wait = 0; wait < 50 && view.IsAlive; wait++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Task.Delay(20);
        }

        await Assert.That(view.IsAlive).IsFalse();
        await Assert.That(ReferenceEquals(global::app.View.Out.Arrived, global::app.View.Out.Arrived)).IsTrue();
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private async Task<WeakReference> Written(global::app.data.@this record)
    {
        var (judged, view) = await global::app.View.Send.Judge(record, Ctx);
        using var stream = new MemoryStream();
        await (await App.type.list.Mime("application/json").Encode(stream, judged, Ctx, view)).IsSuccess();
        await Assert.That(stream.Length).IsGreaterThan(10);
        return new WeakReference(view);
    }
}
