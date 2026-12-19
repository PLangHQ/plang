namespace app.module.test;

/// <summary>
/// Runs the tests given — the run is the app's test list's (<c>app.test.list.Start</c>): each test in an
/// App of its own, as many at once and under the timeout test's setting says (<c>%!app.test.setting%</c>).
/// Given none, it runs the app's own tests (<c>%!app.test.list%</c>), found under what's tested first.
/// A test's failure is its outcome, never the run's. Returns the tests, each carrying its outcome.
/// </summary>
[Action("start", Cacheable = false)]
public partial class start : IContext
{
    /// <summary>The tests to run (a goal's own discovery); none: the app's own.</summary>
    public partial data.@this<global::app.type.item.list.@this<global::app.test.@this>>? Tests { get; init; }

    // tests that couldn't be found (a path that can't be listed) are the answer, as their refusal
    public async Task<data.@this<global::app.type.item.list.@this<global::app.test.@this>>> Start()
    {
        if (Context.App.test is not { } testing)
            return Context.Error<global::app.type.item.list.@this<global::app.test.@this>>(new NotTesting());
        if (Tests is not { IsInitialized: true })
        {
            var found = await testing.list.Find();
            return found.Success
                ? Context.Ok(await testing.list.Start(testing.list, Context))
                : data.@this<global::app.type.item.list.@this<global::app.test.@this>>.From(found);
        }
        return data.@this<global::app.type.item.list.@this<global::app.test.@this>>.From(
            await Tests!.Use(async tests => (data.@this)Context.Ok(await testing.list.Start(tests, Context))));
    }
}
