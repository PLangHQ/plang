namespace PLang.Tests.App.Modules.channel;

/// <summary>A goal channel's goal gets what is written as <c>%!data%</c>, and by no other name.</summary>
public class ChannelDataTests : variable.NeverSetFixture
{
    [Test]
    public async Task Message_InAChannelsGoal_IsAVariableNeverSet()
    {
        await Goal("Shown", "variable.set(Name=%seen%, Value=%message%)");
        var user = App.actor.list.User;
        await user.Channel.Set(await Make.GoalChannel("shown", Make.Call(Ctx, "Shown"), user));

        var result = await Run("output.write(Data=\"hello\", Channel=\"shown\")");

        await Stops(result, "%message%");
    }
}
