namespace PLang.Tests.App.Modules.webserver;

/// <summary>What a server and each of its routes count of what they answer. Times are handed to the numbers themselves,
/// and a clock the test moves says how old they are.</summary>
public class MetricTests : ServerFixture
{
    // ten requests with known times: count, error, p50, p90, p95, p99 within a quarter of the true one, max exact, in ms
    [Test]
    public async Task TenKnownTimes_GiveTheirNumbers() => Assert.Fail("Not implemented");

    // over http: what is answered is fed to the numbers
    [Test]
    public async Task ARequestOverHttp_IsCounted() => Assert.Fail("Not implemented");

    // each status counts; only 500 and over are an error
    [Test]
    [Arguments(200, false)]
    [Arguments(302, false)]
    [Arguments(404, false)]
    [Arguments(401, false)]
    [Arguments(500, true)]
    [Arguments(503, true)]
    public async Task EachStatusCounts_AndFrom500IsAnError(int status, bool isError) => Assert.Fail("Not implemented");

    // files, an address with no route and a redirect to the one address are not in the server's numbers; a static route
    // has its own
    [Test]
    [Arguments("a file")]
    [Arguments("an address with no route")]
    [Arguments("a redirect to the one address")]
    public async Task WhatIsntAGoals_IsNotInTheServersNumbers(string asked) => Assert.Fail("Not implemented");

    // route["/product/%id%"] counts every product; ["/order"] the GET's, ["POST /order"] the POST's; an address with no
    // route is said as any missing member is
    [Test]
    [Arguments("/product/%id%")]
    [Arguments("/order")]
    [Arguments("POST /order")]
    [Arguments("/nothing")]
    public async Task ARouteIsAskedByTheAddressTheStepWrote(string address) => Assert.Fail("Not implemented");

    // an hour and a minute later: gone from hour, still in day; a day and an hour later: gone from both
    [Test]
    [Arguments(61, false, true)]
    [Arguments(25 * 60, false, false)]
    public async Task WhatIsOld_IsLetGo(int minutesLater, bool inHour, bool inDay) => Assert.Fail("Not implemented");

    // nothing asked yet: count 0, p50 and max empty
    [Test]
    public async Task NothingAskedYet_CountsZero_AndHasNoTimes() => Assert.Fail("Not implemented");

    // the setup runs again: the numbers go on, for a route in both
    [Test]
    public async Task ASetupAgain_KeepsTheNumbers() => Assert.Fail("Not implemented");

    // 10,000 routes hold nothing for numbers when none is asked; less than 1 KB each when each was asked once
    [Test, NotInParallel]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TenThousandRoutes_HoldLittleForTheirNumbers(bool asked) => Assert.Fail("Not implemented");

    // 10,000 requests from many threads: count is exact
    [Test]
    public async Task ManyThreads_CountExactly() => Assert.Fail("Not implemented");
}
