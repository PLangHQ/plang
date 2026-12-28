namespace PLang.Tests.App.Modules.modifier;

/// <summary>
/// A run cut off by a deadline says where it was stuck: the errors of the run (<c>%!error.list%</c>) hold the failure of
/// the action that was cut off, before the timeout that is the answer. The steps are formal, run as a goal's.
/// </summary>
public class TimeoutRecordTests : sensitive_.SensitiveFixture
{
    private const string Said = "on.error(Recovery=[output.write(Data=\"said %!error.key%;\")])";

    // the errors recorded, each the action it is of and its key
    private string Recorded => string.Join(", ", Ctx.call.Audit.Select(error => $"{error.call?.Action?.Name} {error.Key}"));

    [Test]
    public async Task TheActionCutOff_IsRecordedBeforeItsTimeout_WhichIsTheErrorInPlay()
    {
        Listen();

        await Run($"timer.sleep(Duration=\"60s\"); on.timeout(After=\"200ms\"); {Said}");

        await Assert.That(Output).Contains("said Timeout;");
        await Assert.That(Recorded).IsEqualTo("sleep ServiceError, sleep Timeout");
    }

    // the outer deadline is past, so the inner clause's after throws: the sleep is recorded before it
    [Test]
    public async Task AnActionCutOffByAnOuterDeadline_UnderATimeoutOfItsOwn_IsRecorded()
    {
        await Goal("Slow", "timer.sleep(Duration=\"60s\"); on.timeout(After=\"50s\")");
        Listen();

        await Run($"goal.call(Name=\"Slow\"); on.timeout(After=\"3s\"); {Said}");

        await Assert.That(Output).Contains("said Timeout;");
        await Assert.That(Recorded).StartsWith("sleep ServiceError").And.EndsWith("call Timeout");
    }
}
