namespace PLang.Tests.App.Modules.variable;

/// <summary>Section B of .bot/never-set/architect/plan/test.md: a question about a variable never set stops too.</summary>
public class NeverSetQuestionTests : NeverSetFixture
{
    private const string Branches = " { output.write(Data=\"body\") }; condition.else() { output.write(Data=\"else\") }";

    private async Task Asks(string condition)
    {
        Listen();

        var result = await Run($"condition.if({condition}){Branches}");

        await Stops(result, "%nme%");
        await Assert.That(Output).IsEqualTo("").Because("neither the body nor the else ran");
    }

    // B1
    [Test]
    [Arguments("Left=%nme%")]
    [Arguments("Left=%nme%, Operator=\"==\", Right=null")]
    [Arguments("Left=%nme%, Operator=\"!=\", Right=null")]
    [Arguments("Left=%nme%, Operator=\"==\", Right=\"x\"")]
    [Arguments("Left=%nme%, Operator=\"!=\", Right=\"x\"")]
    [Arguments("Left=%nme%, Operator=\"isempty\"")]
    [Arguments("Left=%nme%, Operator=\"isnotempty\"")]
    [Arguments("Left=%nme%, Operator=\"contains\", Right=\"x\"")]
    [Arguments("Left=%nme%, Operator=\"notcontains\", Right=\"x\"")]
    [Arguments("Left=%nme%, Operator=\"startswith\", Right=\"x\"")]
    [Arguments("Left=%nme%, Operator=\"notstartswith\", Right=\"x\"")]
    [Arguments("Left=%nme%, Operator=\"endswith\", Right=\"x\"")]
    [Arguments("Left=%nme%, Operator=\"notendswith\", Right=\"x\"")]
    [Arguments("Left=%nme%, Operator=\"in\", Right=[\"x\"]")]
    [Arguments("Left=%nme%, Operator=\"notin\", Right=[\"x\"]")]
    [Arguments("Left=%nme%, Operator=\"is\", Right=\"number\"")]
    [Arguments("Left=%nme%, Operator=\"isnot\", Right=\"number\"")]
    public Task B1_AnIfOnOneNeverSet_Stops(string condition) => Asks(condition);

    // B2
    [Test]
    [Arguments("Left=null, Operator=\"==\", Right=%nme%")]
    [Arguments("Left=\"x\", Operator=\"==\", Right=%nme%")]
    [Arguments("Left=\"x\", Operator=\"!=\", Right=%nme%")]
    [Arguments("Left=\"x\", Operator=\"contains\", Right=%nme%")]
    [Arguments("Left=\"x\", Operator=\"notcontains\", Right=%nme%")]
    [Arguments("Left=\"x\", Operator=\"startswith\", Right=%nme%")]
    [Arguments("Left=\"x\", Operator=\"endswith\", Right=%nme%")]
    [Arguments("Left=\"x\", Operator=\"in\", Right=%nme%")]
    [Arguments("Left=\"x\", Operator=\"is\", Right=%nme%")]
    public Task B2_TheSameOnTheRight_Stops(string condition) => Asks(condition);

    // B3 (green today)
    [Test]
    public Task B3_OrderingOneNeverSet_Stops() => Asks("Left=%nme%, Operator=\">\", Right=18");

    // B4
    [Test]
    public async Task B4_AnElseIfOnOneNeverSet_Stops()
    {
        Listen();

        var result = await Run("condition.if(Left=false, Operator=\"==\", Right=true) { output.write(Data=\"a\") }; "
            + "condition.elseif(Left=%nme%, Operator=\"==\", Right=null) { output.write(Data=\"b\") }; "
            + "condition.else() { output.write(Data=\"c\") }");

        await Stops(result, "%nme%");
        await Assert.That(Output).IsEqualTo("");
    }

    // B4
    [Test]
    public async Task B4_ACompareOfOneNeverSet_Stops()
    {
        var result = await Run("condition.compare(Left=%nme%, Operator=\"==\", Right=null); variable.set(Name=%r%, Value=%!data%)");

        await Stops(result, "%nme%");
        await Assert.That(await IsSet("r")).IsFalse();
    }

    // B5: with VariableNotFound, not as a failed assertion
    [Test]
    [Arguments("assert.compare(Left=%nme%, Operator=\"isempty\")")]
    [Arguments("assert.compare(Left=%nme%, Operator=\"isnotempty\")")]
    [Arguments("assert.compare(Left=%nme%, Operator=\"==\", Right=true)")]
    [Arguments("assert.compare(Left=%nme%, Operator=\"==\", Right=false)")]
    [Arguments("assert.compare(Left=%nme%, Operator=\"==\", Right=\"x\")")]
    [Arguments("assert.compare(Left=%nme%, Operator=\"!=\", Right=\"x\")")]
    [Arguments("assert.compare(Left=%nme%, Operator=\"contains\", Right=\"x\")")]
    [Arguments("assert.compare(Left=%nme%, Operator=\"notcontains\", Right=\"x\")")]
    public async Task B5_AnAssertOnOneNeverSet_StopsAsMissing(string step)
    {
        var result = await Run(step);

        await Stops(result, "%nme%");
        await Assert.That(result.Error).IsNotTypeOf<global::app.error.AssertionError>();
    }

    // B6
    [Test]
    public async Task B6_APassingAssertionNamingOneNeverSetInItsMessage_Stops()
    {
        var result = await Run("assert.compare(Left=1, Operator=\"==\", Right=1, Message=\"name is %nme%\")");

        await Stops(result, "%nme%");
    }

    // B7: the error says the two ways out as its fix
    [Test]
    public async Task B7_TheErrorsFix_NamesSetDefaultAndAskingWhetherItExists()
    {
        var result = await Run("condition.if(Left=%nme%, Operator=\"==\", Right=null) { output.write(Data=\"body\") }");

        await Stops(result, "%nme%");
        var fix = ((global::app.error.@this)result.Error!).FixSuggestion ?? "";
        await Assert.That(fix).Contains("set default");
        await Assert.That(fix).Contains("exists");
    }

    // B8
    [Test]
    public async Task B8_ABranchNotReached_IsNotAsked()
    {
        Listen();

        var result = await Run("condition.if(Left=true, Operator=\"==\", Right=true) { output.write(Data=\"a\") }; "
            + "condition.elseif(Left=%nme%, Operator=\"==\", Right=null) { output.write(Data=\"b\") }");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("a\n");
    }

    // B9
    [Test]
    public async Task B9_ABodyThatDoesNotRun_IsNotAsked()
    {
        Listen();

        var result = await Run("condition.if(Left=false, Operator=\"==\", Right=true) { output.write(Data=%nme%) }",
            "output.write(Data=\"after\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("after\n");
    }

    // B10
    [Test]
    public async Task B10_ARecoveryOfAStepThatSucceeds_IsNotAsked()
    {
        await Goal("Callee", "output.write(Data=\"recovering\")");
        Listen();

        var result = await Run("output.write(Data=\"ok\"); on.error(Recovery=[goal.call(Name=\"Callee\", Parameter=[{a: %nme%}])])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("ok\n");
    }
}
