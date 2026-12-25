using System.Net;
using System.Net.Http;
using app.module.http.code;
using app.module.llm.code;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>
/// Stage 2: a step that takes a value out of the program. A secret it names, alone or in a text it builds, goes out with its
/// characters; a value that only holds one stops the step, which names the field; what plang keeps about it shows ****.
/// </summary>
[Category("2")]
public class SensitiveSentTests : SensitiveFixture
{
    private sealed class Wire : HttpMessageHandler
    {
        public string? Url { get; private set; }
        public string Headers { get; private set; } = "";
        public string? Body { get; private set; }
        public int Calls { get; private set; }
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
        public string Answer { get; set; } = "{}";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Url = request.RequestUri!.ToString();
            Headers = request.Headers.ToString();
            Body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(Status) { Content = new StringContent(Answer, System.Text.Encoding.UTF8, "application/json") };
        }
    }

    private readonly Wire _wire = new();

    private void Listening()
    {
        App.Code.Register<IHttp>(new Default(_wire) { Name = "wire" });
        App.Code.SetDefault<IHttp>("wire");
    }

    // the password, and a form that only holds it
    private async Task Held()
    {
        Listening();
        await Secret("password");
        await Run("variable.set(Name=%form%, Value={\"user\": \"ingi\", \"password\": %password%})");
        await IsSecret("form.password");
    }

    private async Task Succeeds(params string[] steps)
    {
        var result = await Run(steps);
        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    private async Task StopsNamingTheField(params string[] steps)
    {
        var result = await Run(steps);
        await StopsKeeping(result);
        await Assert.That(result.Error!.Message).Contains("password");
    }

    // ── an http request ──

    [Test]
    [Arguments("http.request(Url=\"http://api.test/%password%\", Unsigned=true)", "url")]
    [Arguments("http.request(Url=\"http://api.test/x?key=%password%\", Unsigned=true)", "url")]
    [Arguments("http.request(Url=\"http://api.test/x\", Header={\"X-Key\": %password%}, Unsigned=true)", "header")]
    [Arguments("http.request(Url=\"http://api.test/x\", Header={\"Authorization\": \"Bearer %password%\"}, Unsigned=true)", "header")]
    [Arguments("http.request(Url=\"http://api.test/x\", Header={\"X-Key\": %form.password%}, Unsigned=true)", "header")]
    [Arguments("http.request(Url=\"http://api.test/x\", Method=\"POST\", Body=%password%, Unsigned=true)", "body")]
    [Arguments("http.request(Url=\"http://api.test/x\", Method=\"POST\", Body=\"key=%password%\", Unsigned=true)", "body")]
    [Arguments("http.request(Url=\"http://api.test/x\", Method=\"POST\", Body={\"password\": %password%}, Unsigned=true)", "body")]
    [Arguments("http.request(Url=\"http://api.test/x\", Method=\"POST\", Body={\"password\": %password%}, Content={\"mime\": \"application/x-www-form-urlencoded\"}, Unsigned=true)", "body")]
    public async Task ARequest_NamingTheSecret_SendsItsCharacters(string step, string part)
    {
        await Held();

        await Succeeds(step);

        var sent = part switch { "url" => _wire.Url, "header" => _wire.Headers, _ => _wire.Body };
        await Assert.That(sent).IsNotNull();
        await Assert.That(sent!).Contains(Password);
        await Assert.That(sent!).DoesNotContain("****");
    }

    [Test]
    [Arguments("http.request(Url=\"http://api.test/x\", Method=\"POST\", Body=%form%, Unsigned=true)")]
    [Arguments("http.request(Url=\"http://api.test/x\", Method=\"POST\", Body={\"data\": %form%}, Unsigned=true)")]
    [Arguments("http.request(Url=\"http://api.test/x\", Method=\"POST\", Body=%form%, Content={\"mime\": \"application/x-www-form-urlencoded\"}, Unsigned=true)")]
    [Arguments("http.request(Url=\"http://api.test/x\", Method=\"POST\", Body=\"Got %form%\", Unsigned=true)")]
    [Arguments("http.request(Url=\"http://api.test/x?q=%form%\", Unsigned=true)")]
    [Arguments("http.request(Url=\"http://api.test/x\", Header={\"X-Form\": %form%}, Unsigned=true)")]
    [Arguments("http.request(Url=\"http://api.test/x\", Header=%form%, Unsigned=true)")]
    public async Task ARequest_OfAValueHoldingOne_Stops_AndSendsNothing(string step)
    {
        await Held();

        await StopsNamingTheField(step);

        await Assert.That(_wire.Calls).IsEqualTo(0);
    }

    [Test]
    [Arguments("%response!Url%")]
    [Arguments("%response!RequestHeaders%")]
    public async Task WhatIsKeptOfARequest_ShowsTheMask(string kept)
    {
        await Held();
        Listen();

        await Succeeds("http.request(Url=\"http://api.test/x?key=%password%\", Header={\"Authorization\": \"Bearer %password%\"}, Unsigned=true)",
            "variable.set(Name=%response%, Value=%!data%)", $"output.write(Data={kept})");

        await Assert.That(_wire.Url!).Contains(Password);
        await Assert.That(Output).Contains("****");
        await Assert.That(Output).DoesNotContain(Password);
        var debug = await Written(await Ctx.Variable.Get("response"), global::app.View.Debug);
        await Assert.That(debug).DoesNotContain(Password);
    }

    // refused by the server, or never reaching it: the error says nothing of the secret
    [Test]
    [Arguments(HttpStatusCode.Unauthorized)]
    [Arguments(HttpStatusCode.InternalServerError)]
    public async Task ARefusedRequest_ErrorHoldsNoSecret(HttpStatusCode status)
    {
        await Held();
        _wire.Status = status;

        var result = await Run("http.request(Url=\"http://api.test/x?key=%password%\", Header={\"X-Key\": %password%}, Unsigned=true)");

        await Assert.That(_wire.Url!).Contains(Password);
        await Keeps(result, Password);
    }

    // ── a file ──

    private async Task<string> Text(string file) => await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, file));

    [Test]
    [Arguments("%password%", "out.txt")]
    [Arguments("\"key=%password%\"", "out.txt")]
    [Arguments("{\"password\": %password%}", "out.json")]
    [Arguments("[%password%]", "out.json")]
    public async Task AFile_NamingTheSecret_HoldsItsCharacters(string value, string file)
    {
        await Held();

        await Succeeds($"file.save(Path=\"/{file}\", Value={value})");

        await Assert.That(await Text(file)).Contains(Password);
        await Assert.That(await Text(file)).DoesNotContain("****");
    }

    [Test]
    [Arguments("%form%", "out.json")]
    [Arguments("{\"data\": %form%}", "out.json")]
    [Arguments("\"Got %form%\"", "out.txt")]
    [Arguments("%form%", "out.plang")]
    public async Task AFile_OfAValueHoldingOne_Stops_AndIsNotWritten(string value, string file)
    {
        await Held();

        await StopsNamingTheField($"file.save(Path=\"/{file}\", Value={value})");

        await Assert.That(System.IO.File.Exists(System.IO.Path.Combine(Dir, file))).IsFalse();
    }

    // ── the terminal ──

    private string Marker => System.IO.Path.Combine(Dir, "ran.txt");

    private string Shell(string script, string more = "") => $"terminal.start(App=\"//bin/sh\", Parameter=[\"-c\", \"{script}\", \"sh\"{more}])";

    private async Task Ran() => await Assert.That((await Text("ran.txt")).Trim()).Contains(Password);

    [Test]
    [Arguments(", %password%", Password)]
    [Arguments(", \"--key=%password%\"", "--key=" + Password)]
    public async Task AProgramsParameter_IsTheCharacters(string parameter, string got)
    {
        await App.GivePrograms();
        await Held();

        await Succeeds(Shell($"echo $1 > {Marker}", parameter));

        await Assert.That((await Text("ran.txt")).Trim()).IsEqualTo(got);
    }

    [Test]
    public async Task AProgramsEnvironment_IsTheCharacters()
    {
        await App.GivePrograms();
        await Held();

        await Succeeds($"terminal.start(App=\"//bin/sh\", Parameter=[\"-c\", \"echo $TOKEN > {Marker}\"], Environment={{\"TOKEN\": %password%}})");

        await Ran();
    }

    [Test]
    public async Task AProgramsInput_IsTheCharacters()
    {
        await App.GivePrograms();
        await Held();

        await Succeeds($"terminal.start(App=\"//bin/sh\", Parameter=[\"-c\", \"cat > {Marker}\"], Input=%password%)");

        await Ran();
    }

    // what a program reads on its pipe is sent to it, as its input is
    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("%password%", true)]
    [Arguments("{\"code\": %password%}", true)]
    [Arguments("%form%", false)]
    [Arguments("{\"data\": %form%}", false)]
    public async Task AProgramsPipe_GetsTheCharacters_AndNothingForOneInside(string value, bool goes)
    {
        await App.GivePrograms();
        await Held();
        await Succeeds($"terminal.open(App=\"//bin/sh\", Parameter=[\"-c\", \"head -n 1 <&3 > {Marker}\"], Pipe=true)",
            "variable.set(Name=%program%, Value=%!data%)");

        // the pipe has no name for a step to write to: written on the channel itself, with what a step wrote
        var program = (global::app.module.terminal.type.process.@this)(await (await Ctx.Variable.Get("program")).Value())!;
        var step = await Ctx.Action($"output.write(Data={value})");
        var written = await program.pipe!.WriteAsync(step["Data"]!.Data(Ctx));

        if (!goes)
        {
            await StopsKeeping(written);
            await Assert.That(written.Error!.Key).IsEqualTo("SecretInside");
            await Run("terminal.stop(Process=%program%)");
            // stopped before it made its file, the program got nothing either
            if (System.IO.File.Exists(System.IO.Path.Combine(Dir, "ran.txt"))) await Assert.That(await Text("ran.txt")).IsEmpty();
            return;
        }
        await Assert.That(written.Success).IsTrue().Because(Why(written));
        await Succeeds("terminal.wait(Process=%program%)");
        await Ran();
        await Assert.That(await Text("ran.txt")).DoesNotContain("****");
    }

    [Test]
    public async Task ALineSentToARunningProgram_IsTheCharacters()
    {
        await App.GivePrograms();
        await Held();

        await Succeeds($"terminal.open(App=\"//bin/sh\", Parameter=[\"-c\", \"read line; echo $line > {Marker}\"])",
            "variable.set(Name=%program%, Value=%!data%)",
            "terminal.send(Data=%password%, Process=%program%)",
            "terminal.wait(Process=%program%)");

        await Ran();
    }

    [Test]
    [Arguments("terminal.start(App=\"//bin/sh\", Parameter=%held%)")]
    [Arguments("terminal.start(App=\"//bin/sh\", Parameter=[\"-c\", \"echo ran\", \"sh\", %form%])")]
    [Arguments("terminal.start(App=\"//bin/sh\", Parameter=[\"-c\", \"echo ran\"], Environment={\"TOKEN\": %form%})")]
    [Arguments("terminal.start(App=\"//bin/sh\", Parameter=[\"-c\", \"cat\"], Input=\"Got %form%\")")]
    public async Task AProgramGivenAValueHoldingOne_Stops_AndDoesNotStart(string step)
    {
        await App.GivePrograms();
        await Held();
        await Run($"variable.set(Name=%held%, Value=[\"-c\", \"echo ran > {Marker}\", \"sh\", %form%])");

        await StopsNamingTheField(step);

        await Assert.That(System.IO.File.Exists(Marker)).IsFalse();
    }

    // the variable is the secret itself: that the option takes a list makes it one argument, not a secret inside something
    [Test]
    [Arguments("terminal.start(App=\"//bin/echo\", Parameter=%password%)")]
    [Arguments("terminal.start(App=\"//bin/echo\", Parameter=[%password%])")]
    public async Task ASecretAsAllTheArguments_IsSent(string step)
    {
        await App.GivePrograms();
        await Secret("password");

        var result = await Run(step);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()?.Trim()).IsEqualTo(Password);
    }

    [Test]
    public async Task AVariableHoldingTheArguments_WithASecretAmongThem_Stops_NamingIt()
    {
        await App.GivePrograms();
        await Secret("password");
        await Run($"variable.set(Name=%line%, Value=[\"x\", %password%])");

        var result = await Run("terminal.start(App=\"//bin/echo\", Parameter=%line%)");

        await StopsKeeping(result);
        await Assert.That(result.Error!.Key).IsEqualTo("SecretInside");
        await Assert.That(result.Error.Message).Contains("line").And.DoesNotContain("****");
    }

    // an option that takes a dict makes none of a secret, whoever sends it
    [Test]
    [Arguments("terminal.start(App=\"//bin/echo\", Environment=%password%)")]
    [Arguments("http.request(Url=\"http://api.test/x\", Header=%password%, Unsigned=true)")]
    [Arguments("http.request(Url=\"http://api.test/x\", DefaultHeaders=%password%, Unsigned=true)")]
    public async Task ASecretAsADict_IsRefused_NamingNoCharacters(string step)
    {
        await App.GivePrograms();
        await Asking();
        await Secret("password");

        var result = await Run(step);
        Console.WriteLine("PROBE " + Why(result));

        await StopsKeeping(result);
    }

    [Test]
    public async Task AProgramThatIsNotFound_ErrorHoldsNoSecret()
    {
        await App.GivePrograms();
        await Held();

        var result = await Run("terminal.start(App=\"no-such-program-here\", Parameter=[%password%])");

        await StopsKeeping(result);
    }

    // ── an llm message ──

    private const string Said = "{\"choices\":[{\"index\":0,\"message\":{\"role\":\"assistant\",\"content\":\"hello\"},\"finish_reason\":\"stop\"}],\"model\":\"m\",\"usage\":{\"prompt_tokens\":1,\"completion_tokens\":1,\"total_tokens\":2}}";

    private async Task Asking()
    {
        await Held();
        _wire.Answer = Said;
        await Succeeds("variable.set(Name=%!llm.setting.key%, Value=\"sk-made-up\")");
    }

    // an llm reads, as a person does: it is always shown the mask (decision 41), and never stops for a secret
    [Test]
    [Arguments("\"my code is %password%\"", "my code is ****")]
    [Arguments("%password%", "****")]
    [Arguments("\"Got %form%\"", "****")]
    [Arguments("%form%", "ingi")]
    [Arguments("%list%", "ingi")]
    public async Task AMessageToAnLlm_IsShownTheMask(string content, string said)
    {
        await Asking();
        await Run("variable.set(Name=%list%, Value=[\"ingi\", %password%])");

        await Succeeds($"llm.query(Message=[{{Role: \"user\", Content: {content}}}])");

        await Assert.That(_wire.Body!).Contains(said);
        await Assert.That(_wire.Body!).Contains("****");
        await Assert.That(_wire.Body!).DoesNotContain(Password);
    }

    // messages a variable holds are made as the step's own are
    [Test]
    [Arguments("%password%", "****")]
    [Arguments("{\"Role\": \"user\", \"Content\": %form%}", "ingi")]
    [Arguments("[{\"Role\": \"system\", \"Content\": \"be brief\"}, {\"Role\": \"user\", \"Content\": %form%}]", "be brief")]
    public async Task MessagesAVariableHolds_AreShownTheMask(string value, string said)
    {
        await Asking();
        await Run($"variable.set(Name=%messages%, Value={value})");

        await Succeeds("llm.query(Message=%messages%)");

        await Assert.That(_wire.Body!).Contains(said);
        await Assert.That(_wire.Body!).Contains("****");
        await Assert.That(_wire.Body!).DoesNotContain(Password);
    }

    // with no secret, what a value says; characters a variable held that look like one are only characters
    [Test]
    [Arguments("{\"a\": 1.5}", "1.5")]
    [Arguments("42", "42")]
    [Arguments("[\"x\", \"y\"]", "x")]
    public async Task AContentWithNoSecret_IsWhatItSays(string value, string said)
    {
        await Asking();
        await Run($"variable.set(Name=%content%, Value={value})");

        await Succeeds("llm.query(Message=[{Role: \"user\", Content: %content%}])");

        await Assert.That(_wire.Body!).Contains(said);
        await Assert.That(_wire.Body!).DoesNotContain("app.type");
    }

    // a message with no variable in it is made as any other is
    [Test]
    [Arguments("{\"a\": 1.5}", "1.5")]
    [Arguments("[\"x\", \"y\"]", "x")]
    [Arguments("\"hello\"", "hello")]
    public async Task ALiteralContent_IsWhatItSays(string content, string said)
    {
        await Asking();

        await Succeeds($"llm.query(Message=[{{Role: \"user\", Content: {content}}}])");

        await Assert.That(_wire.Body!).Contains(said);
        await Assert.That(_wire.Body!).DoesNotContain("app.type");
    }

    // a message whose content is no text yet is never written as one with no content
    [Test]
    public async Task AMessageNotYetMadeText_IsNotWritten()
    {
        var action = await Ctx.Action("llm.query(Message=[{Role: \"user\", Content: {\"a\": 1.5}}])");
        var list = await action["Message"]!.Data(Ctx).As<global::app.type.item.list.@this<LlmMessage>>().Value();
        using var stream = new MemoryStream();

        var written = await App.type.list.Mime("application/json").Encode(stream, Ctx.Ok(list!.Clr<List<LlmMessage>>()![0]), Ctx, global::app.View.Store);

        await Assert.That(written.Success).IsFalse();
        await Assert.That(written.Error!.Key).IsEqualTo("ContentNotText").Because(Why(written));
        await Assert.That(stream.Length).IsEqualTo(0);
    }

    // messages already made, one of them still holding what its content was given as
    [Test]
    public async Task AListOfMessagesAlreadyMade_SendsWhatEachSays()
    {
        await Asking();
        var action = await Ctx.Action("llm.query(Message=[{Role: \"user\", Content: {\"a\": 1.5}, Images: [\"x.png\"]}, {Role: \"system\", Content: \"hello\"}])");
        var made = await action["Message"]!.Data(Ctx).As<global::app.type.item.list.@this<LlmMessage>>().Value();
        var query = new global::app.module.llm.query(Ctx) { Message = new global::app.type.item.list.@this<LlmMessage>(made!.Clr<List<LlmMessage>>()!, made.Type) };

        var messages = await query.Messages(Ctx);

        await messages.IsSuccess();
        var said = (await messages.Value())!.Clr<List<LlmMessage>>()!;
        await Assert.That(said.Select(message => $"{message.Role}: {message.Content}")).IsEquivalentTo(["user: {\"a\":1.5}", "system: hello"]);
        await Assert.That(said[0].Images!).IsEquivalentTo(["x.png"]);
    }

    // bytes are no text to read: an image has its own place in a message
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AnImageOrBytesAsContent_Stops_SayingWhereAnImageGoes(bool isImage)
    {
        await Asking();
        var bytes = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");
        await global::app.type.item.path.@this.Resolve("pixel.png", Ctx).WriteBytes(bytes, Ctx);
        if (isImage) await Succeeds("file.read(Path=\"pixel.png\"); variable.set(Name=%content%, Value=%!data%)");
        else await Ctx.Variable.Set(new global::app.data.@this("content", bytes, context: Ctx));

        foreach (var message in new[] { "[{Role: \"user\", Content: %content%}]", "%content%" })
        {
            var result = await Run($"llm.query(Message={message})");

            await Assert.That(result.Success).IsFalse();
            await Assert.That(result.Error!.Message).Contains("Images").Because(Why(result));
        }
        await Assert.That(_wire.Calls).IsEqualTo(0);
    }

    [Test]
    public async Task AContentThatLooksLikeAVariable_IsNeverRead()
    {
        await Asking();
        await Ctx.Variable.Set(new global::app.data.@this("form",
            Ctx.Json.Parse(System.Text.Json.JsonDocument.Parse("{\"note\": \"say %password%\"}").RootElement.Clone()), context: Ctx));

        await Succeeds("llm.query(Message=[{Role: \"user\", Content: %form%}])");

        await Assert.That(_wire.Body!).Contains("%password%");
        await Assert.That(_wire.Body!).DoesNotContain(Password);
    }

    // what is kept of the message holds the same text (decision 49): a test's saved answers hold the question
    [Test]
    [Arguments("%password%")]
    [Arguments("%form%")]
    [Arguments("%list%")]
    public async Task WhatIsKeptOfAMessage_HoldsTheMask(string content)
    {
        await Asking();
        await Run("variable.set(Name=%list%, Value=[\"ingi\", %password%])");
        var saved = new global::app.module.llm.code.Saved(global::app.type.item.path.@this.Resolve("/Kept.test.goal", Ctx),
            App.Code.Get<IAnswer>().Provider!);
        App.Code.Register<IAnswer>(saved);
        App.Code.SetDefault<IAnswer>(saved.Name);

        await Succeeds($"llm.query(Message=[{{Role: \"user\", Content: {content}}}], Cache=\"skip\")");
        await (await saved.Keep(Ctx)).IsSuccess();

        var kept = await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "Kept.test.llm.json"));
        await Assert.That(kept).Contains("****");
        await Assert.That(kept).DoesNotContain(Password);
    }

    // ── named is what the step wrote (decision 51) ──

    [Test]
    [Arguments("Body={\"data\": %form%}")]
    [Arguments("Body=\"Got %form%\"")]
    [Arguments("Body={\"a\": %password%, \"b\": %form%}")]
    public async Task ASecretInsideSomethingBigger_Stops_NamingItsField(string body)
    {
        await Held();

        var result = await Run($"http.request(Url=\"http://api.test/x\", Method=\"POST\", {body}, Unsigned=true)");

        await StopsKeeping(result);
        await Assert.That(result.Error!.Message).Contains("form.password");
        await Assert.That(_wire.Calls).IsEqualTo(0);
    }

    // ── a setting's secret was named by whoever wrote the setting (decision 53) ──

    [Test]
    [Arguments("{\"Authorization\": \"Bearer %password%\"}", "Bearer " + Password)]
    [Arguments("{\"X-Key\": %password%, \"X-Other\": \"plain\"}", Password)]
    public async Task ADefaultHeader_HoldingASecret_IsSentWithIt(string headers, string sent)
    {
        await Held();
        await Succeeds($"variable.set(Name=%!http.request.setting.defaultheaders%, Value={headers})");

        await Succeeds("http.request(Url=\"http://api.test/x\", Unsigned=true)");

        await Assert.That(_wire.Headers).Contains(sent);
        await Assert.That(_wire.Headers).DoesNotContain("****");
    }

    [Test]
    public async Task ATerminalSettingsSecret_ReachesTheProgram()
    {
        await App.GivePrograms();
        await Held();
        await Succeeds("variable.set(Name=%!terminal.setting.environment%, Value={\"TOKEN\": %password%})");

        await Succeeds($"terminal.start(App=\"//bin/sh\", Parameter=[\"-c\", \"echo $TOKEN > {Marker}\"])");

        await Ran();
    }

    [Test]
    public async Task AStepsOwnHeaders_WithASecretInside_Stop()
    {
        await Held();
        await Run("variable.set(Name=%headers%, Value={\"X-Key\": %password%})");

        var result = await Run("http.request(Url=\"http://api.test/x\", Header=%headers%, Unsigned=true)");

        await StopsKeeping(result);
        await Assert.That(result.Error!.Message).Contains("X-Key");

        await Assert.That(_wire.Calls).IsEqualTo(0);
    }

    // the answers a test keeps are committed with it: the question is held masked, and is still found
    [Test]
    public async Task ATestsSavedAnswers_HoldTheMask_AndAreFoundAgain()
    {
        await Asking();
        var file = System.IO.Path.Combine(Dir, "Ask.test.llm.json");

        async Task Asked()
        {
            var saved = new global::app.module.llm.code.Saved(global::app.type.item.path.@this.Resolve("/Ask.test.goal", Ctx),
                App.Code.Get<IAnswer>().Provider!);
            App.Code.Register<IAnswer>(saved);
            App.Code.SetDefault<IAnswer>(saved.Name);
            var result = await (await Ctx.Action("llm.query(Message=[{Role: \"user\", Content: \"my code is %password%\"}], Cache=\"skip\")")).Start(Ctx);
            await Assert.That(result.Success).IsTrue().Because(Why(result));
            await (await saved.Keep(Ctx)).IsSuccess();
        }

        await Asked();
        var kept = await System.IO.File.ReadAllTextAsync(file);
        await Asked();

        await Assert.That(_wire.Calls).IsEqualTo(1).Because("the file holds the question");
        await Assert.That(kept).Contains("my code is ****");
        await Assert.That(kept).DoesNotContain(Password);
    }
}
