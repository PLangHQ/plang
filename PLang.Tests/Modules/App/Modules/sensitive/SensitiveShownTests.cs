namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>A showing gives ****, and stays so. (The llm's key is pinned by llm.MissingKeyTests.)</summary>
[Category("1a")]
public class SensitiveShownTests : SensitiveFixture
{
    [Test]
    [Arguments("output.write(Data=%password%)")]
    [Arguments("output.write(Data=\"it is %password%\")")]
    [Arguments("output.write(Data={\"password\": %password%})")]
    [Arguments("output.write(Data=[%password%])")]
    public async Task WriteOut_ShowsTheMask(string step)
    {
        Listen();
        await Secret("password");

        var result = await Run(step);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains("****");
        await Assert.That(Output).DoesNotContain(Password);
    }

    [Test]
    public async Task Debug_ShowsTheMask()
    {
        await Secret("password");
        await Run("variable.set(Name=%form%, Value={\"password\": %password%})");

        foreach (var name in new[] { "password", "form" })
        {
            var debug = await Written(await Ctx.Variable.Get(name), global::app.View.Debug);
            await Assert.That(debug).Contains("****");
            await Assert.That(debug).DoesNotContain(Password);
        }
    }

    [Test]
    public async Task AnError_ShownAndWrittenOut_HoldsNoSecret()
    {
        Listen();
        await Secret("password");

        var result = await Run("assert.compare(Left=%password%, Operator=\"==\", Right=\"x\");on.error(Recovery=[output.write(Data=%!error%)])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).DoesNotContain(Password);
    }

    [Test]
    [Arguments("", true)]
    [Arguments(Password, false)]
    public async Task IsEmpty_AsksTheCharacters(string typed, bool empty)
    {
        await Secret("password", typed);

        await Answers("Left=%password%, Operator=\"isempty\"", empty);
    }
}
