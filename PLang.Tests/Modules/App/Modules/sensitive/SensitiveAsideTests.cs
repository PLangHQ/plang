namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>What a step says beside its work when a secret, or a message, can't be taken: the reason, never a secret, and
/// never another reason in its place.</summary>
public class SensitiveAsideTests : SensitiveFixture
{
    // the message is the author's: when it can't be written the assert still fails, in its own words, and says why. (A
    // variable never set stops the step before the assert compares; a field its value doesn't have is met here.)
    [Test]
    public async Task AFailedAssert_WhoseMessageCantBeWritten_SaysWhy()
    {
        var result = await Run("variable.set(Name=%user%, Value={\"name\": \"Jón\"})",
            "assert.compare(Left=false, Message=\"%user.nme% is out\")");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("AssertionFailed");
        await Assert.That(result.Error.Message).StartsWith("Expected: true, Actual: false");
        await Assert.That(result.Error.list.Single().Key).IsEqualTo("VariableNotFound");
        await Assert.That(result.Error.list.Single().Message).Contains("nme");
    }

    [Test]
    public async Task AFailedAssert_WithItsMessage_HasNoCause()
    {
        await Ctx.Variable.Set("name", "Jón");

        var result = await Run("assert.compare(Left=false, Message=\"%name% is out\")");

        await Assert.That(result.Error!.Message).StartsWith("Jón is out");
        await Assert.That(result.Error.list.Count).IsEqualTo(0);
    }

    // a hidden secret drives every comparison, so it stops whatever it is compared with
    [Test]
    [Arguments("hash")]
    [Arguments("base64")]
    [Arguments("binary")]
    public async Task AHiddenSecret_ComparedWithAHash_ABase64_OrBytes_Stops(string type)
    {
        await Secret("hidden", "****");
        if (type == "hash") await Run("crypto.hash(Data=\"abc\")", "variable.set(Name=%other%, Value=%!data%)");
        else await Run($"variable.set(Name=%other%, Value=\"abc\", Type=\"{type}\")");
        var other = await (await Ctx.Variable.Get("other")).Value();
        await Assert.That(other!.Type.Name).IsEqualTo(type);

        foreach (var condition in new[] { "Left=%hidden%, Operator=\"==\", Right=%other%", "Left=%other%, Operator=\"==\", Right=%hidden%" })
        {
            var result = await Run($"condition.if({condition}) {{ variable.set(Name=%ran%, Value=true) }}");

            await Assert.That(result.Success).IsFalse().Because(condition);
            await Assert.That(result.Error!.Key).IsEqualTo("SecretHidden").Because(condition);
        }
    }

    // a key that can't be read is not an empty one
    [Test]
    public async Task ACacheKeyHoldingASecret_SaysItCantBeRead()
    {
        await Secret("password");

        var result = await Run("math.add(A=1, B=1); on.cache(Duration=\"60s\", Key=\"user-%password%\")");

        await StopsKeeping(result);
        await Assert.That(result.Error!.Message).DoesNotContain("empty");
        await Assert.That(result.Error.list.Count).IsEqualTo(1);
    }

    // what the key must be, never what was sent
    [Test]
    [Arguments("%!llm.setting.key%")]
    [Arguments("%!app.module.llm.decider.setting.key%")]
    public async Task ANumberSetAsAKey_IsRefused_SayingWhatItMustBe(string key)
    {
        var result = await Run($"variable.set(Name={key}, Value=4711)");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Message).Contains("a text").And.Contains("number");
        await Assert.That(result.Error.Message).DoesNotContain("Clr").And.DoesNotContain("4711");
    }

    // a dict as text with a secret written into it is a secret, as a template is
    [Test]
    public async Task ADictHoldingOne_SetAsAText_StopsWhenHashed()
    {
        await Secret("password");
        var set = await Run("variable.set(Name=%d%, Value={\"p\": %password%})", "variable.set(Name=%t%, Value=%d%, Type=\"text\")");
        await Assert.That(set.Success).IsTrue().Because(Why(set));
        await Assert.That((await (await Ctx.Variable.Get("t")).Value())!.Type.Name).IsEqualTo("sensitive");

        await StopsKeeping(await Run("crypto.hash(Data=%t%)"));
    }
}
