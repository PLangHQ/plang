namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>
/// An option that is only shown (an error's message and fix, an ask's question, an assert's message) shows a text built
/// from a secret as write out does: the text whole, the secret in it ****.
/// </summary>
[Category("1d")]
public class ShowingOptionTests : SensitiveFixture
{
    [Test]
    public async Task Throw_ShowsItsMessageAndItsFix()
    {
        await Secret("code");

        var result = await Run("error.throw(Message=\"the code %code% is spent\", FixSuggestion=\"ask for one after %code%\")");

        await Assert.That(result.Error!.Message).IsEqualTo("the code **** is spent");
        await Assert.That(result.Error.FixSuggestion).IsEqualTo("ask for one after ****");
        await Keeps(result, Password);
    }

    [Test]
    public async Task Throw_OfADict_ShowsItsJson()
    {
        await Secret("password");
        await Run("variable.set(Name=%form%, Value={\"name\": \"a\", \"password\": %password%})");

        var result = await Run("error.throw(Message=%form%)");

        await Assert.That(result.Error!.Message).IsEqualTo("{\"name\":\"a\",\"password\":\"****\"}");
    }

    // every assert that fails, its message filled in and the secret in it masked
    [Test]
    [Arguments("assert.compare(Left=2, Operator=\"==\", Right=1, ")]
    [Arguments("assert.compare(Left=1, Operator=\"!=\", Right=1, ")]
    [Arguments("assert.compare(Left=false, Operator=\"==\", Right=true, ")]
    [Arguments("assert.compare(Left=true, Operator=\"==\", Right=false, ")]
    [Arguments("assert.compare(Left=1, Operator=\"isempty\", ")]
    [Arguments("assert.compare(Left=null, Operator=\"isnotempty\", ")]
    [Arguments("assert.compare(Left=\"abc\", Operator=\"contains\", Right=\"x\", ")]
    [Arguments("assert.compare(Left=\"abc\", Operator=\"notcontains\", Right=\"a\", ")]
    [Arguments("assert.compare(Left=1, Operator=\">\", Right=2, ")]
    [Arguments("assert.compare(Left=2, Operator=\"<\", Right=1, ")]
    public async Task AFailedAssert_FillsItsMessage(string assert)
    {
        await Ctx.Variable.Set("name", "Jón");
        await Secret("code");

        var plain = await Run(assert + "Message=\"for %name%\")");
        var secret = await Run(assert + "Message=\"for %name%, code %code%\")");

        await Assert.That(plain.Error!.Message).StartsWith("for Jón — ");
        await Assert.That(secret.Error!.Message).StartsWith("for Jón, code **** — ");
    }

    // the question a terminal shows, and the %message% a goal channel gets
    [Test]
    public async Task Ask_ShowsItsQuestion()
    {
        Listen();
        await Secret("code");
        var input = new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes("yes\n"));
        var user = App.actor.list.User;
        user.Channel.Register(new global::app.channel.type.stream.@this(user.Channel, global::app.channel.list.@this.Input,
            input, global::app.channel.ChannelDirection.Input, ownsStream: true) { Mime = "text/plain" });

        await Run("output.ask(Question=\"is it %code%?\")");

        await Assert.That(Output).Contains("is it ****?");
        await Assert.That(Output).DoesNotContain(Password);
    }
}
