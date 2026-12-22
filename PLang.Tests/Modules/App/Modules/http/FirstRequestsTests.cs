using System.Net;
using System.Net.Http;
using app.module.http;
using app.module.http.code;

namespace PLang.Tests.App.Modules.http;

/// <summary>
/// One http provider is shared by every request asking through it: its first requests, come at once, each get the client
/// of their redirect kind, made once, and none of them fails for another's.
/// </summary>
public class FirstRequestsTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_first_requests_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_dir);
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    private sealed class Answering : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("ok") });
    }

    // Many first requests at once through one provider, each of its own redirect kind (follow, up to i): every one
    // answers. A fresh provider each round, so each round's requests are all first ones.
    [Test]
    public async Task ManyFirstRequestsAtOnce_ThroughOneProvider_AllAnswer()
    {
        await using var app = global::PLang.Tests.Parent.App(_dir).Compact();
        var context = app.actor.list.System.Context;
        for (var round = 0; round < 20; round++)
        {
            using var provider = new Default(new Answering()) { Name = $"test{round}" };
            app.Code.Register<IHttp>(provider);
            app.Code.SetDefault<IHttp>($"test{round}");
            var go = new TaskCompletionSource();
            var requests = Enumerable.Range(1, 64).Select(max => Task.Run(async () =>
            {
                var action = new request(context)
                {
                    Url = (global::app.type.item.text.@this)"https://api.example.com/x",
                    Unsigned = (global::app.type.item.@bool.@this)true,
                    Redirect = new global::app.data.@this("Redirect",
                        new Dictionary<string, object> { ["follow"] = true, ["max"] = max }, context: context)
                        .As<global::app.module.http.type.redirect.@this>(),
                };
                await go.Task;
                return await new global::app.goal.step.action.composed.@this(action, context).Start(context);
            })).ToArray();
            go.SetResult();
            var answers = await Task.WhenAll(requests);

            var failed = answers.Where(answer => !answer.Success).ToList();
            await Assert.That(failed).IsEmpty()
                .Because($"round {round}: {string.Join("; ", failed.Select(f => $"[{f.Error?.Key}] {f.Error?.Message}").Distinct())}");
        }
    }
}
