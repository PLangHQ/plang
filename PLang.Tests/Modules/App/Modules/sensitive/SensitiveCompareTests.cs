namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>
/// A secret answers only whether it is empty and whether it is equal: compared by its characters, exactly as written, with
/// another secret or a text. It has no order, and it is asked nothing about its letters.
/// </summary>
public class SensitiveCompareTests : SensitiveFixture
{
    [Test, Category("1a")]
    [Arguments("==", "the-same", true)]
    [Arguments("!=", "the-same", false)]
    [Arguments("==", "another", false)]
    [Arguments("!=", "another", true)]
    [Arguments("==", "The-Same", false)]
    public async Task TwoSecrets_AreComparedByTheirCharacters(string op, string again, bool answer)
    {
        await Secret("password", "the-same");
        await Secret("again", again);

        await Answers($"Left=%password%, Operator=\"{op}\", Right=%again%", answer);
    }

    // a text ignores capitals, a password must not: either side
    [Test, Category("1a")]
    [Arguments("Left=%password%, Operator=\"==\", Right=\"Abc\"", false)]
    [Arguments("Left=%password%, Operator=\"==\", Right=\"abc\"", true)]
    [Arguments("Left=\"Abc\", Operator=\"==\", Right=%password%", false)]
    [Arguments("Left=\"abc\", Operator=\"==\", Right=%password%", true)]
    [Arguments("Left=%password%, Operator=\"!=\", Right=\"Abc\"", true)]
    public async Task ASecretAndAText_AreComparedExactly(string condition, bool answer)
    {
        await Secret("password", "abc");

        await Answers(condition, answer);
    }

    // whatever the answer would be
    [Test, Category("1a")]
    [Arguments("Left=%password%, Operator=\"contains\", Right=\"123\"")]
    [Arguments("Left=%password%, Operator=\"contains\", Right=\"zzz\"")]
    [Arguments("Left=%password%, Operator=\"notcontains\", Right=\"123\"")]
    [Arguments("Left=\"123\", Operator=\"in\", Right=%password%")]
    public async Task ASecret_ContainsNothingItSays(string condition) => await IsAskedNothing(condition);

    // the secret on contains' right side, and startswith/endswith on either; a text holding **** is true for every password today
    [Test, Category("1b")]
    [Arguments("Left=%password%, Operator=\"startswith\", Right=\"ab\"")]
    [Arguments("Left=%password%, Operator=\"notstartswith\", Right=\"ab\"")]
    [Arguments("Left=%password%, Operator=\"endswith\", Right=\"cd\"")]
    [Arguments("Left=%password%, Operator=\"notendswith\", Right=\"cd\"")]
    [Arguments("Left=\"my ****\", Operator=\"contains\", Right=%password%")]
    [Arguments("Left=\"xx-ab123cd-yy\", Operator=\"notcontains\", Right=%password%")]
    [Arguments("Left=\"**** and more\", Operator=\"startswith\", Right=%password%")]
    [Arguments("Left=\"ends in ****\", Operator=\"endswith\", Right=%password%")]
    [Arguments("Left=%password%, Operator=\"in\", Right=\"xx-ab123cd-yy\"")]
    public async Task ASecret_IsAskedNothingAboutItsLetters(string condition) => await IsAskedNothing(condition);

    // a value's letters are asked through item; only a secret stops, the rest answer what they did
    [Test, Category("1a")]
    [Arguments("Left=12345, Operator=\"startswith\", Right=\"12\"", true)]
    [Arguments("Left=12345, Operator=\"contains\", Right=\"23\"", false)]
    [Arguments("Left=[\"a\", \"b\"], Operator=\"startswith\", Right=\"a\"", false)]
    [Arguments("Left=[\"a\", \"b\"], Operator=\"contains\", Right=\"b\"", true)]
    public async Task ANumberAndAList_AnswerAboutTheirLetters_AsTheyDid(string condition, bool answer)
        => await Answers(condition, answer);

    private async Task IsAskedNothing(string condition)
    {
        await Secret("password", "ab123cd");

        var result = await Run($"condition.if({condition}) {{ variable.set(Name=%ran%, Value=true) }}");

        await StopsKeeping(result, "ab123cd");
        await Assert.That(await IsSet("ran")).IsFalse();
    }

    [Test, Category("1a")]
    [Arguments("the-same", true)]
    [Arguments("The-Same", false)]
    [Arguments("another", false)]
    public async Task AListOfSecrets_Contains_AnEqualOne(string asked, bool answer)
    {
        await Secret("one", "the-same");
        await Secret("password", asked);
        await Run("variable.set(Name=%passwords%, Value=[%one%])");
        await IsSecret("passwords[0]");

        await Answers("Left=%passwords%, Operator=\"contains\", Right=%password%", answer);
        await Answers("Left=%password%, Operator=\"in\", Right=%passwords%", answer);

        var result = await Run("list.contains(ListName=%passwords%, Value=%password%)", "variable.set(Name=%has%, Value=%!data%)");
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("has")).IsEqualTo(answer ? "true" : "false");
    }

    [Test, Category("1a")]
    [Arguments("Left=%password%, Operator=\"<\", Right=\"b\"")]
    [Arguments("Left=%password%, Operator=\">\", Right=\"b\"")]
    [Arguments("Left=\"b\", Operator=\"<\", Right=%password%")]
    public async Task ASecret_HasNoOrder(string condition)
    {
        await Secret("password");

        var result = await Run($"condition.if({condition}) {{ variable.set(Name=%ran%, Value=true) }}");

        await StopsKeeping(result);
        await Assert.That(await IsSet("ran")).IsFalse();
    }

    // the ask-twice check, as an assert
    [Test, Category("1a")]
    public async Task AssertEquals_OfTheSameAnswerTwice_Passes()
    {
        await Secret("password");
        await Secret("again");

        var result = await Run("assert.compare(Left=%again%, Operator=\"==\", Right=%password%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    [Test, Category("1a")]
    public async Task AFailedAssert_ShowsTheMask()
    {
        await Secret("password");

        var result = await Run("assert.compare(Left=%password%, Operator=\"==\", Right=\"x\")");

        await StopsKeeping(result);
    }

    // a comparison that can't be answered doesn't say what it held
    [Test, Category("1a")]
    public async Task ASecretAgainstANumber_Stops_OrIsFalse_WithoutSayingIt()
    {
        await Secret("password");

        var result = await Run("condition.if(Left=%password%, Operator=\"==\", Right=5) { variable.set(Name=%ran%, Value=true) }");

        await Keeps(result, Password);
        await Assert.That(await IsSet("ran")).IsFalse();
    }
}
