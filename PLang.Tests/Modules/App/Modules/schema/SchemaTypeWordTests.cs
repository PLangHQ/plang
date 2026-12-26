namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, row 35a (decision 52): a type equals the word it is printed as, however it's said.</summary>
public class SchemaTypeWordTests : SchemaFixture
{
    private async Task Answers(string left, string op, string right, string answer)
    {
        await Succeeds("variable.set(Name=%is%, Value=false)",
            $"condition.if(Left={left}, Operator=\"{op}\", Right={right}) {{ variable.set(Name=%is%, Value=true) }}");
        await Assert.That(await Text("is")).IsEqualTo(answer).Because($"{left} {op} {right}");
    }

    [Test]
    [Arguments("==", "createUser", "true")]
    [Arguments("==", "CREATEUSER", "true")]
    [Arguments("==", "dict", "false")]
    [Arguments("!=", "dict", "true")]
    [Arguments("!=", "createUser", "false")]   // mine: and the other way round
    public async Task S35a_ATypeComparedWithAWord(string op, string word, string answer)
    {
        await Made($"{{{Sent}}}");

        await Answers("%form!type%", op, $"\"{word}\"", answer);
    }

    /// <summary>Red until Ingi says yes to the addition it takes (<c>item.Is</c> virtual, answered by <c>type</c>): a
    /// developer writes these with no quotes, and means what <c>==</c> says.</summary>
    [Test]
    [Arguments("createUser")]
    [Arguments("dict")]                        // what the type is of, as the value itself
    public async Task WaitsForIngi_S35a_IsAskedOfAType(string word)
    {
        await Made($"{{{Sent}}}");

        await Answers("%form!type%", "is", $"\"{word}\"", "true");
    }

    [Test]
    public async Task S35a_APlainNumbersType_EqualsNumber()
    {
        await Succeeds("variable.set(Name=%n%, Value=3)");

        await Answers("%n!type%", "==", "\"number\"", "true");
    }

    [Test]
    public async Task S35a_AListOfOrdersType_EqualsItsPrintedName()
    {
        await Made("[{id: 1}]", Orders);

        await Answers("%form!type%", "==", "\"list<order>\"", "true");
    }

    [Test]
    [Arguments("\"a\"", "\"b\"", "true")]
    [Arguments("\"a\"", "3", "false")]
    public async Task S35a_TwoTypes_AreComparedAsTypes(string one, string other, string answer)
    {
        await Succeeds($"variable.set(Name=%a%, Value={one})", $"variable.set(Name=%b%, Value={other})");

        await Answers("%a!type%", "==", "%b!type%", answer);
    }
}
