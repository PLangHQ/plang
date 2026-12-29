using app.module.matrix.cached;

namespace app.module.matrix.cached
{
    // An option marked [Sensitive], and an answer that tells one run from the next.
    [global::app.module.Action("answer")]
    public partial class Secret : global::app.module.IContext
    {
        private static int _runs;

        [global::app.SensitiveAttribute]
        public partial global::app.data.@this<global::app.type.item.text.@this> ApiKey { get; init; }

        public Task<global::app.data.@this> Start()
            => Task.FromResult(Context.Ok($"run {System.Threading.Interlocked.Increment(ref _runs)}"));
    }
}

namespace PLang.Tests.Generator.Matrix.Snapshot
{
    /// <summary>
    /// A cache a program binds on every start of an action (<c>on.event</c> holding <c>on.cache</c>) is keyed by what
    /// each action C# put together really holds, a sensitive option too: one that differs never gets another's answer.
    /// </summary>
    public class BoundCacheTests
    {
        // one on.event binds one side of a moment; a cache looks up before and stores after, so both are bound
        private static async Task Bind(global::app.@this app, string action)
        {
            await Bind(app, action, "before");
            await Bind(app, action, "after");
        }

        private static async Task Bind(global::app.@this app, string action, string when)
        {
            var context = app.actor.list.User.Context;
            var formal = $"on.event(Event=%!app.module.{action}.on.start%, When={when},Action=on.cache(Duration=\"10m\"))";
            var step = new global::app.goal.step.@this(app.type.list) { Text = formal };
            var read = await new global::app.goal.step.action.formal.Reader(step, app.module).Read(formal, context);
            await read.IsSuccess();
            var actions = ((global::app.goal.step.action.list.@this)read.Peek()).Items(context)
                .Select(row => (global::app.goal.step.action.@this)row.Peek()).ToArray();
            var goal = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(app,
                global::PLang.Tests.Shared.Make.Goal(context, "Bind", global::PLang.Tests.Shared.Make.Step(formal, actions)));
            await (await goal.Start(context)).IsSuccess();
        }

        private static async Task<string> Started(global::app.actor.context.@this context, global::app.module.ICodeGenerated seed)
        {
            var result = await new global::app.goal.step.action.composed.@this(seed, context).Start(context);
            await result.IsSuccess();
            return (await result.Value())!.ToString()!;
        }

        [Test]
        public async Task TwoRequestsDifferingInAnOption_GetTheirOwnAnswers()
        {
            using var server = new global::PLang.Tests.App.Types.PathTests.Http.HttpTestServer();
            var first = server.MapStoredBody("first"u8.ToArray(), "text/plain");
            var second = server.MapStoredBody("second"u8.ToArray(), "text/plain");
            await using var app = global::PLang.Tests.Root.App("/app").Testing();
            var context = app.actor.list.User.Context;
            await Bind(app, "http.request");

            Task<string> Request(string url) => Started(context, new global::app.module.http.request(context)
            {
                Url = context.Ok<global::app.type.item.text.@this>(url),
                Unsigned = context.Ok<global::app.type.item.@bool.@this>(true),
            });

            await Assert.That(await Request(first)).IsEqualTo("first");
            await Assert.That(await Request(second)).IsEqualTo("second");
            // the cache is bound, so what the two asserts above say is said of a cache: the same request is not sent again
            await Assert.That(await Request(first)).IsEqualTo("first");
            await Assert.That(server.Requests.Count).IsEqualTo(2);
        }

        [Test]
        public async Task TwoSecretsInASensitiveOption_GetTheirOwnAnswers()
        {
            await using var app = global::PLang.Tests.Root.App("/app").Testing();
            var context = app.actor.list.User.Context;
            app.module.Register("cached", "answer", typeof(Secret));
            await Bind(app, "cached.answer");

            Task<string> With(string secret) => Started(context,
                new Secret(context) { ApiKey = context.Ok<global::app.type.item.text.@this>(secret) });

            var one = await With("sk-made-up-one");
            await Assert.That(await With("sk-made-up-two")).IsNotEqualTo(one);
            await Assert.That(await With("sk-made-up-one")).IsEqualTo(one);
        }
    }
}
