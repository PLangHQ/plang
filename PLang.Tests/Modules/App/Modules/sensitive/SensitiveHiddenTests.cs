using item = global::app.type.item.@this;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>
/// A message from another app holds its secret as ****. Read here that is a secret whose characters are the four stars: it
/// was hidden by who sent it, and hash, verify and == with it stop, saying what they saw. Relayed it is still ****.
/// </summary>
public class SensitiveHiddenTests : SensitiveFixture
{
    public enum Arrived { AsAMessage, ThenSavedAndRead }

    /// <summary><c>%hidden%</c> as it arrives: a secret written for others and read here.</summary>
    private async Task Hidden(Arrived how, string name = "hidden")
    {
        App.TestIdentity();
        await App.Test().list.Open();
        var sent = await Written(new global::app.data.@this(name, Sensitive(Password), context: Ctx), global::app.View.Out);
        await Assert.That(sent).DoesNotContain(Password);
        var received = await App.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(sent), Ctx, view: global::app.View.Out);
        await received.Value();
        await Assert.That(received.Success).IsTrue().Because(Why(received));
        if (how == Arrived.ThenSavedAndRead)
        {
            await (await App.store.Set("secret", name, received)).IsSuccess();
            received = await App.store.Get<item>("secret", name);
        }
        received.Name = name;
        await Ctx.Variable.Set(received);
        await IsSecret(name);
    }

    private async Task StopsAsHidden(string step)
    {
        var result = await Run(step, "variable.set(Name=%out%, Value=%!data%)");

        await Assert.That(result.Success).IsFalse().Because("the step should stop on a hidden secret");
        // it says what it saw
        await Assert.That(result.Error!.Message).Contains("****");
        await Assert.That(await IsSet("out")).IsFalse();
    }

    [Test, Category("1a")]
    [Arguments(Arrived.AsAMessage, "crypto.hash(Data=%hidden%)")]
    [Arguments(Arrived.ThenSavedAndRead, "crypto.hash(Data=%hidden%)")]
    [Arguments(Arrived.AsAMessage, "crypto.verify(Data=%hidden%, Hash=\"bSmy+4aVLg51sR8HPfbYywdKIQCJS73F3im5EM4HLOI=\")")]
    [Arguments(Arrived.ThenSavedAndRead, "crypto.verify(Data=%hidden%, Hash=\"bSmy+4aVLg51sR8HPfbYywdKIQCJS73F3im5EM4HLOI=\")")]
    public async Task HashAndVerify_OfAHiddenSecret_Stop(Arrived how, string step)
    {
        await Hidden(how);

        await StopsAsHidden(step);
    }

    [Test, Category("1a")]
    [Arguments(Arrived.AsAMessage, "Left=%hidden%, Operator=\"==\", Right=\"abc\"")]
    [Arguments(Arrived.AsAMessage, "Left=\"abc\", Operator=\"==\", Right=%hidden%")]
    [Arguments(Arrived.AsAMessage, "Left=%hidden%, Operator=\"==\", Right=\"****\"")]
    [Arguments(Arrived.AsAMessage, "Left=%hidden%, Operator=\"==\", Right=%hidden%")]
    [Arguments(Arrived.AsAMessage, "Left=%hidden%, Operator=\"!=\", Right=\"abc\"")]
    [Arguments(Arrived.ThenSavedAndRead, "Left=%hidden%, Operator=\"==\", Right=\"abc\"")]
    public async Task Equals_WithAHiddenSecret_OnEitherSide_Stops(Arrived how, string condition)
    {
        await Hidden(how);

        await StopsAsHidden($"condition.if({condition}) {{ variable.set(Name=%ran%, Value=true) }}");
        await Assert.That(await IsSet("ran")).IsFalse();
    }

    // two passwords from two messages: today and after, never equal
    [Test, Category("1a")]
    public async Task TwoHiddenSecrets_AreNotCompared()
    {
        await Hidden(Arrived.AsAMessage, "first");
        await Hidden(Arrived.AsAMessage, "second");

        await StopsAsHidden("condition.if(Left=%first%, Operator=\"==\", Right=%second%) { variable.set(Name=%ran%, Value=true) }");
    }

    [Test, Category("1a")]
    [Arguments(Arrived.AsAMessage)]
    [Arguments(Arrived.ThenSavedAndRead)]
    public async Task AHiddenSecret_RelayedOrShown_IsStillTheMask(Arrived how)
    {
        await Hidden(how);

        var relayed = await Written(await Ctx.Variable.Get("hidden"), global::app.View.Out);
        Listen();
        var result = await Run("output.write(Data=%hidden%)");

        await Assert.That(relayed).Contains("****");
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains("****");
    }

    // a text built from a secret arrives with the mask in it: that was hidden too
    [Test, Category("1d")]
    [Arguments("crypto.hash(Data=%got%)")]
    [Arguments("condition.if(Left=%got%, Operator=\"==\", Right=\"abc\") { variable.set(Name=%ran%, Value=true) }")]
    [Arguments("condition.if(Left=\"Hello Jón, your code is ****\", Operator=\"==\", Right=%got%) { variable.set(Name=%ran%, Value=true) }")]
    public async Task ASecretThatContainsTheMask_IsHiddenToo(string step)
    {
        await Secret("got", "Hello Jón, your code is ****");

        await StopsAsHidden(step);
        await Assert.That(await IsSet("ran")).IsFalse();
    }

    // there is one, it just isn't here
    [Test, Category("1a")]
    public async Task AHiddenSecret_IsNotEmpty()
    {
        await Hidden(Arrived.AsAMessage);

        await Answers("Left=%hidden%, Operator=\"isempty\"", false);
    }

    /// <summary>The hash of <paramref name="text"/>, as base64.</summary>
    private async Task<string> HashOf(string text, string algorithm)
    {
        await Ctx.Variable.Set("mask", text);
        var result = await Run($"crypto.hash(Data=%mask%, Algorithm=\"{algorithm}\")", "variable.set(Name=%digest%, Value=%!data%)");
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        return ((global::app.module.crypto.type.hash.@this)(await (await Ctx.Variable.Get("digest")).Value())!).ToBase64();
    }

    // a hash made from a hidden secret before this branch: with the quotes (its json text) or without
    [Test, Category("1a")]
    [Arguments("keccak256", "\"****\"", "text")]
    [Arguments("keccak256", "****", "text")]
    [Arguments("sha256", "\"****\"", "text")]
    [Arguments("sha256", "****", "text")]
    [Arguments("keccak256", "\"****\"", "secret")]
    [Arguments("sha256", "\"****\"", "secret")]
    [Arguments("keccak256", "****", "secret")]
    [Arguments("sha256", "****", "secret")]
    public async Task Verify_AgainstTheMasksOwnHash_Stops(string algorithm, string hashed, string typed)
    {
        var mask = await HashOf(hashed, algorithm);
        if (typed == "secret") await Secret("password");
        else await Ctx.Variable.Set("password", "\"****\"");

        var result = await Run($"crypto.verify(Data=%password%, Hash=\"{mask}\", Algorithm=\"{algorithm}\")",
            "variable.set(Name=%ok%, Value=%!data%)");

        await Assert.That(result.Success).IsFalse().Because("a hash of **** was made from a hidden secret");
        // the programmer is told to set the password again
        await Assert.That(result.Error!.Key).IsEqualTo("HashOfMask").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains("password");
        await Assert.That(await IsSet("ok")).IsFalse();
        await Keeps(result, Password);
    }
}
