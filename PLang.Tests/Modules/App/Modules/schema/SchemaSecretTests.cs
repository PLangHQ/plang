using System.Net;
using app.module.http.code;

namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, a secret in the data (rows 20a, 20b, 45h, 45k; decisions 25 and 27): it stays a secret. A step
/// that uses it gets its characters or stops; only a showing gives ****.</summary>
public class SchemaSecretTests : SchemaFixture
{
    // made up, and of a length nothing else in an error would have
    private const string Password = "Zq7xK-made-up-and-only-in-the-secret-4471";

    private sealed class Wire : HttpMessageHandler
    {
        public string? Body { get; private set; }
        public int Calls { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") };
        }
    }

    private readonly Wire _wire = new();

    // %password% is what `ask ... secretly` answers
    private async Task Secret()
    {
        App.Code.Register<IHttp>(new Default(_wire) { Name = "wire" });
        App.Code.SetDefault<IHttp>("wire");
        await Ctx.Variable.Set(new global::app.data.@this("password",
            new global::app.type.item.sensitive.@this(Password, App.type.list[typeof(global::app.type.item.sensitive.@this)]),
            context: Ctx));
    }

    private async Task ShowsOnlyTheMask(string written)
    {
        Listen();
        await Succeeds($"output.write(Data={written})");
        await Assert.That(Output).Contains("****");
        await Assert.That(Output).DoesNotContain(Password);
    }

    private async Task StopsKeepingIt(string step, params string[] words)
    {
        var result = await Run(step);

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        foreach (var word in words)
            await Assert.That(result.Error!.Message).Contains(word);
        await Assert.That(result.Error!.Message).DoesNotContain(Password);
        await Assert.That(result.Error.ToString()).DoesNotContain(Password);
    }

    // ── 20a: a secret in a text field ──

    private async Task Login()
    {
        await Secret();
        File("login.schema.json", """
            { "type": "object", "properties": { "user": { "type": "string" }, "password": { "type": "string" } } }
            """);
        await Made("{user: \"jon\", password: %password%}", "login.schema.json");
    }

    [Test]
    [Arguments("%form.password%")]
    [Arguments("%form%")]
    public async Task S20a_ASecretInATextField_IsShownAsTheMask(string written)
    {
        await Login();

        await ShowsOnlyTheMask(written);
    }

    [Test]
    public async Task S20a_ASecretInATextField_NamedInARequest_IsSent()
    {
        await Login();

        await Succeeds("http.request(Url=\"http://api.test/x\", Method=\"POST\", Body={\"p\": %form.password%}, Unsigned=true)");

        await Assert.That(_wire.Body).Contains(Password);
        await Assert.That(_wire.Body).DoesNotContain("****");
    }

    [Test]
    public async Task S20a_TheWholeValueSent_Stops_NamingTheField()
    {
        await Login();

        await StopsKeepingIt("http.request(Url=\"http://api.test/x\", Method=\"POST\", Body=%form%, Unsigned=true)",
            "form.password");

        await Assert.That(_wire.Calls).IsEqualTo(0);
    }

    // ── 20b: a secret where the field is a whole number ──

    [Test]
    public async Task S20b_ASecretForAWholeNumber_IsAProblem_SayingNothingOfIt()
    {
        await Secret();

        await Refused($"{{{Sent}, age: %password%}}", sent: [Password, "****"]);

        await HasProblem("age", "type");
        // nor how long it is
        var length = Password.Length.ToString();
        await Assert.That(await Text("message")).DoesNotContain(length);
        foreach (var problem in await Problems())
            await Assert.That(problem.Message).DoesNotContain(length);
        await Assert.That(await IsSet("form")).IsFalse();
    }

    // ── 45h: a dict with a secret inside, as text ──

    private async Task FormAsText()
    {
        await Secret();
        await Succeeds("variable.set(Name=%request%, Value={user: \"jon\", password: %password%})",
            "variable.set(Name=%form%, Value=%request%, Type=\"text\")");
        await Assert.That(await Type("form")).IsEqualTo("text");
    }

    [Test]
    public async Task S45h_ADictWithASecret_AsText_IsShownWithTheMask()
    {
        await FormAsText();

        await ShowsOnlyTheMask("%form%");
        await Assert.That(Output).Contains("jon");
    }

    [Test]
    public async Task S45h_ADictWithASecret_AsText_Hashed_Stops()
    {
        await FormAsText();

        await StopsKeepingIt("crypto.hash(Data=%form%)");
    }

    // ── 45k: a secret by itself, as text, is as it was before the `as` ──

    private async Task SecretAsText()
    {
        await Secret();
        await Succeeds("variable.set(Name=%t%, Value=%password%, Type=\"text\")");
    }

    [Test]
    public async Task S45k_ASecretAsText_IsStillShownAsTheMask()
    {
        await SecretAsText();

        await ShowsOnlyTheMask("%t%");
    }

    [Test]
    public async Task S45k_ASecretAsText_HashesItsCharacters()
    {
        await SecretAsText();

        await Succeeds("crypto.hash(Data=%t%); variable.set(Name=%hashed%, Value=%!data%)",
            $"crypto.hash(Data=\"{Password}\"); variable.set(Name=%characters%, Value=%!data%)");

        await Assert.That(await Text("hashed")).IsEqualTo(await Text("characters"));
    }

    [Test]
    public async Task S45k_ASecretAsText_NamedInARequest_IsSent()
    {
        await SecretAsText();

        await Succeeds("http.request(Url=\"http://api.test/x\", Method=\"POST\", Body={\"p\": %t%}, Unsigned=true)");

        await Assert.That(_wire.Body).Contains(Password);
        await Assert.That(_wire.Body).DoesNotContain("****");
    }
}
