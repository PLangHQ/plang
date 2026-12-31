using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using PLang.Tests;
using PLang.Tests.Shared;
using Action = global::app.goal.step.action.@this;
using Goal = global::app.goal.@this;
using Reader = global::app.goal.step.action.formal.Reader;

namespace Bench.mode.web.server;

/// <summary>The program <see cref="web.@this"/> asks, in a process of its own: a folder with its goals and their .pr, whose
/// steps start a web server for http and one for https, each set up by the same goal. It says its two ports on a line, then
/// answers each line it is sent: <c>held</c> with the MB it holds. It ends when no more lines come.</summary>
internal sealed class @this(setting.@this setting) : mode.@this(setting)
{
    /// <summary>What a post sends, and the bytes of the file: 10 kb each.</summary>
    internal const int Size = 10_000;

    internal override async Task<int> Run()
    {
        using var folder = new db.folder.@this();
        await using var app = Born.Root(folder.Path);
        var user = app.actor.list.User;

        await File.WriteAllBytesAsync(folder.At("file.bin"), new byte[Size]);
        await File.WriteAllTextAsync(folder.At("product.json"),
            "[" + string.Join(",", Enumerable.Range(1, 20).Select(id => $$"""{"id":{{id}},"name":"product number {{id}}","price":{{id * 5}}}""")) + "]");
        await File.WriteAllTextAsync(folder.At("page.html"), "<html><body><h1>Products</h1><ul>{% for each in product %}<li>{{ each.name }}: {{ each.price }}</li>{% endfor %}</ul></body></html>");
        await Certificate(folder);

        await Goal("Text", "output.write(Data=\"the text\")");
        await Goal("Page", "file.read(Path=\"product.json\"); variable.set(Name=%product%, Value=%!data%)",
            "ui.render(Template=\"page.html\", Parameter=[{product: %product%}]); output.write(Data=%!data%)");
        await Goal("Post", "variable.set(Name=%sent%, Value=%!user.data%)", "output.write(Data=%sent.name%)");
        // one that waits for somebody else, as a request to another server does, and does nothing meanwhile
        await Goal("Wait", "timer.sleep(Duration=\"100ms\")", "output.write(Data=\"waited\")");
        List<string> configure =
        [
            "route.add(Path=\"/text\", Goal=goal.call(Name=\"Text\"))", "route.add(Path=\"/page\", Goal=goal.call(Name=\"Page\"))",
            "route.add(Path=\"/post\", Goal=goal.call(Name=\"Post\"), Method=POST, Unsigned=true)", "route.static(Path=[\"/file.bin\"])",
            "route.add(Path=\"/wait\", Goal=goal.call(Name=\"Wait\"))",
        ];
        // to find how many at once are best the server's own limit is out of the way
        if (Environment.GetEnvironmentVariable("BENCH_CONCURRENT") is { Length: > 0 } concurrent)
            configure.AddRange([$"variable.set(Name=%!webserver.setting.request.concurrent%, Value={concurrent})",
                "variable.set(Name=%!webserver.setting.request.wait%, Value=\"30s\")"]);
        await Goal("Configure", [.. configure]);
        await Goal("Start", "webserver.start(Port=0, OnStart=goal.call(Name=\"Configure\")); variable.set(Name=%http%, Value=%!data%)",
            "webserver.start(Port=0, Certificate=\"certificate.pem\", Key=\"key.pem\", OnStart=goal.call(Name=\"Configure\")); variable.set(Name=%https%, Value=%!data%)");

        var started = await (await db.program.@this.Read(app, "Start")).Start(user.Context);
        db.program.@this.Must(started);
        Say($"http={await Port("http")} https={await Port("https")}");
        while (await Console.In.ReadLineAsync() is { } line)
            if (line == "held") Say($"held={heap.@this.Held():F1}");
        return 0;

        async Task<int> Port(string name)
            => ((global::app.module.webserver.type.webserver.@this)(await (await user.Context.Variable.Get(name)).Value())!).Port.ToInt32();

        // the goal's .goal and .pr, as a build leaves them, of steps in formal
        async Task Goal(string name, params string[] formal)
        {
            var step = new List<Make.StepDef>();
            foreach (var text in formal)
            {
                var read = await new Reader(new global::app.goal.step.@this(app.type.list) { Text = text }, app.module).Read(text, user.Context);
                db.program.@this.Must(read);
                step.Add(Make.Step(text, ((global::app.goal.step.action.list.@this)read.Peek()).Items(user.Context).Select(row => (Action)row.Peek()).ToArray()));
            }
            Goal goal = Make.Goal(user.Context, name, $"/{name}.goal", [.. step]);
            Directory.CreateDirectory(folder.At(".build"));
            await File.WriteAllTextAsync(folder.At($"{name}.goal"), name + "\n" + string.Concat(formal.Select(text => $"- {text}\n")));
            await File.WriteAllTextAsync(folder.At($".build/{name.ToLowerInvariant()}.pr"), await user.Context.Pr(goal));
        }
    }

    // A certificate for this machine that nobody trusts, made for the run, and its key.
    private static async Task Certificate(db.folder.@this folder)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("localhost");
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(names.Build());
        using var certificate = request.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddDays(1));
        await File.WriteAllTextAsync(folder.At("certificate.pem"), certificate.ExportCertificatePem());
        await File.WriteAllTextAsync(folder.At("key.pem"), key.ExportPkcs8PrivateKeyPem());
    }
}
