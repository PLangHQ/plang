namespace app.module.test;

/// <summary>
/// Runs the tests given — the run is the app's test list's (<c>app.test.list.Start</c>): each test in an
/// App of its own, as many at once and under the timeout test's setting says (<c>%!app.test.setting%</c>).
/// A test's failure is its outcome, never the run's. Returns the tests, each carrying its outcome.
/// </summary>
[Action("start", Cacheable = false)]
public partial class start : IContext
{
    [IsNotNull]
    public partial data.@this<global::app.type.item.list.@this<global::app.test.@this>> Tests { get; init; }

    // tests that couldn't be found (a path that can't be listed) are the answer, as their refusal
    public async Task<data.@this<global::app.type.item.list.@this<global::app.test.@this>>> Start()
        => Context.App.test is { } testing
            ? data.@this<global::app.type.item.list.@this<global::app.test.@this>>.From(
                await Tests.Use(async tests => (data.@this)Context.Ok(await testing.list.Start(tests, Context))))
            : Context.Error<global::app.type.item.list.@this<global::app.test.@this>>(new NotTesting());
}
