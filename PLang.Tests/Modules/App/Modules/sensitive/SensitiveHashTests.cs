using hash = global::app.module.crypto.type.hash.@this;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>hash and verify read a secret's characters; a value holding one stops and names the field.</summary>
public class SensitiveHashTests : SensitiveFixture
{
    private async Task<string> Digest(string step)
    {
        var result = await Run(step, "variable.set(Name=%digest%, Value=%!data%)");
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        return ((hash)(await (await Ctx.Variable.Get("digest")).Value())!).ToBase64();
    }

    [Test, Category("1a")]
    [Arguments("keccak256")]
    [Arguments("sha256")]
    public async Task ASecretsHash_IsTheHashOfItsCharacters(string algorithm)
    {
        await Secret("password");
        var secret = await Digest($"crypto.hash(Data=%password%, Algorithm=\"{algorithm}\")");
        var text = await Digest($"crypto.hash(Data=\"{Password}\", Algorithm=\"{algorithm}\")");

        await Assert.That(secret).IsEqualTo(text);
    }

    [Test, Category("1a")]
    public async Task TwoSecrets_HaveTwoHashes()
    {
        await Secret("first", "one-secret");
        await Secret("second", "another-secret");
        var first = await Digest("crypto.hash(Data=%first%)");
        var second = await Digest("crypto.hash(Data=%second%)");

        await Assert.That(first).IsNotEqualTo(second);
    }

    // the bug: today every password verifies
    [Test, Category("1a")]
    [Arguments(Password, true)]
    [Arguments("a-wrong-guess", false)]
    [Arguments("zq7xk-only-in-the-secret", false)]
    public async Task Verify_IsTrue_ForTheRightPasswordOnly(string typed, bool right)
    {
        await Secret("stored");
        await Secret("password", typed);

        var result = await Run("crypto.hash(Data=%stored%)", "variable.set(Name=%hash%, Value=%!data%)",
            "crypto.verify(Data=%password%, Hash=%hash%)", "variable.set(Name=%ok%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("ok")).IsEqualTo(right ? "true" : "false");
    }

    // a hash kept as text, made from the same letters: what a password table holds
    [Test, Category("1a")]
    public async Task Verify_ASecret_AgainstTheHashOfItsText_IsTrue()
    {
        await Secret("password");
        var kept = await Digest($"crypto.hash(Data=\"{Password}\")");

        var result = await Run($"crypto.verify(Data=%password%, Hash=\"{kept}\")", "variable.set(Name=%ok%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("ok")).IsEqualTo("true");
    }

    // keccak256 of the json text "****": what every secret hashed to before the branch
    [Test, Category("1a")]
    public async Task AHashOfTheMask_MadeBefore_StopsVerifying()
    {
        await Secret("password");

        var result = await Run("crypto.verify(Data=%password%, Hash=\"5Q96wkKd2ylpaEyqAw++SoX0KpbdB0Hf+GXG4+RHR3c=\")",
            "variable.set(Name=%ok%, Value=%!data%)");

        await StopsKeeping(result);
        await Assert.That(result.Error!.Key).IsEqualTo("HashOfMask").Because(result.Error.Message);
        await Assert.That(await IsSet("ok")).IsFalse();
    }

    [Test]
    public async Task VerifyingAgainstWhatIsNoDigest_NamesIt()
    {
        var result = await Run("variable.set(Name=%digest%, Value=\"not a digest!\")", "crypto.verify(Data=\"a\", Hash=%digest%)");

        await Assert.That(result.Error!.Key).IsEqualTo("InvalidHash").Because(result.Error.Message);
        await Assert.That(result.Error.list.Single().Message).Contains("%digest%");
    }

    [Test]
    public async Task VerifyingAgainstASecret_StopsAsASecret()
    {
        await Secret("digest");

        var result = await Run("crypto.verify(Data=\"a\", Hash=%digest%)");

        await StopsKeeping(result);
        await Assert.That(result.Error!.Key).IsEqualTo("SecretInside").Because(result.Error.Message);
    }

    // a dict or list holding one, however deep
    public static IEnumerable<(string, string)> Holding() =>
    [
        ("variable.set(Name=%form%, Value={\"name\": \"a\", \"password\": %password%})", "form.password"),
        ("variable.set(Name=%form%, Value={\"user\": {\"login\": {\"password\": %password%}}})", "form.user.login.password"),
        ("variable.set(Name=%form%, Value={\"users\": [{\"password\": %password%}]})", "form.users[0].password"),
        ("variable.set(Name=%form%, Value=[\"a\", %password%])", "form[1]"),
    ];

    [Test, Category("1b")]
    [MethodDataSource(nameof(Holding))]
    public async Task HashingAValueThatHoldsASecret_Stops(string set, string path)
    {
        await Secret("password");
        await Run(set);
        await IsSecret(path);

        var result = await Run("crypto.hash(Data=%form%)", "variable.set(Name=%digest%, Value=%!data%)");

        await StopsKeeping(result);
        await Assert.That(await IsSet("digest")).IsFalse();
        // it says which field to hash by itself
        if (path.Contains("password")) await Assert.That(result.Error!.Message).Contains("password");
    }

    [Test, Category("1b")]
    public async Task VerifyingAValueThatHoldsASecret_Stops()
    {
        await Secret("password");
        await Run("variable.set(Name=%form%, Value={\"password\": %password%})");
        await IsSecret("form.password");

        var result = await Run("crypto.verify(Data=%form%, Hash=\"5Q96wkKd2ylpaEyqAw++SoX0KpbdB0Hf+GXG4+RHR3c=\")");

        await StopsKeeping(result);
        await Assert.That(result.Error!.Message).Contains("password");
    }

    // the field itself hashes
    [Test, Category("1a")]
    public async Task TheSecretField_HashedByItself_IsItsCharacters()
    {
        await Secret("password");
        await Run("variable.set(Name=%form%, Value={\"password\": %password%})");

        var field = await Digest("crypto.hash(Data=%form.password%)");
        var text = await Digest($"crypto.hash(Data=\"{Password}\")");

        await Assert.That(field).IsEqualTo(text);
    }
}
