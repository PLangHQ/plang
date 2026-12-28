using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.builder;

/// <summary>
/// What the build refuses in an answer, by its code alone: <c>%!data%</c> first in a block when the step doesn't name it,
/// an assert of a value written in the step. A key the step doesn't write is asked of the decider. A refused answer is
/// asked again: here the writer's second answer is right, and is what is saved.
/// </summary>
public class DataBuildTests : RefusedAnswerBuildTests
{
    // whether the first answer was taken: the writer asked once. Refused: asked again, the second saved
    private Task<bool> Taken(string step, string answer, string second)
        => Taken([step], [answer[4..]], [second[4..]]);

    // the decider is certain of what both answers hold, so no refusal is one of its picks
    private void Certain(string[] answer, string[] second)
    {
        _certain = [.. Enumerable.Range(0, answer.Length).SelectMany(at => Actions(answer[at]).Intersect(Actions(second[at]))
            .SelectMany(action => new[] { $"s{at}_{action}", $"s{at}_@recovery.{action}" }))];

        // and it chooses each step's first action, as it chooses a main action
        for (var at = 0; at < second.Length; at++)
        {
            var main = Actions(second[at]).First().Split('.');
            _choice[$"s{at}_@module"] = main[0];
            _choice[$"s{at}_{main[0]}"] = main[1];
        }

        static IEnumerable<string> Actions(string line)
            => System.Text.RegularExpressions.Regex.Matches(line, @"(?<![\w.%!])([a-z]+\.[a-zA-Z]+)\(").Select(match => match.Groups[1].Value);
    }

    private async Task Built(string source)
    {
        var built = await Build(source);
        await Assert.That(built.Success).IsTrue().Because(built.Error == null ? "" : string.Join(" | ",
            Causes(built.Error).Select(cause => cause.Message)) + " || " + Steps()?.ToJsonString());
    }

    // ── %!data% first in a block ──

    [Test]
    [Arguments("if %x% is true, write out \"a\"",
        "[0] condition.if(Left=%x%) { output.write(Data=%!data%) }",
        "[0] condition.if(Left=%x%) { output.write(Data=\"a\") }")]
    [Arguments("call Missing, on error write out \"a\"",
        "[0] goal.call(Name=\"Missing\"); on.error(Recovery=[output.write(Data=%!data%)])",
        "[0] goal.call(Name=\"Missing\"); on.error(Recovery=[output.write(Data=\"a\")])")]
    [Arguments("for each %people% as %person%, write out \"a\"",
        "[0] loop.foreach(Collection=%people%, Item=%person%); output.write(Data=%!data%)",
        "[0] loop.foreach(Collection=%people%, Item=%person%); output.write(Data=\"a\")")]
    public async Task DataFirstInABlock_TheStepNotNamingIt_IsRefused_AndSaysToWriteTheValue(string step, string wrong, string right)
    {
        await Assert.That(await Taken(step, wrong, right)).IsFalse().Because("%!data% first in a block holds nothing the step meant");

        await Assert.That(Steps()![0]!["code"]!.ToJsonString()).DoesNotContain("!data");
        // the writer is told what to do instead
        await Assert.That(_requests[1]).Contains("!data").And.Contains("the step names");
    }

    [Test]
    [Arguments("if %x% is true, write out %!data%", "[0] condition.if(Left=%x%) { output.write(Data=%!data%) }")]
    [Arguments("call Missing, on error write out %!data%",
        "[0] goal.call(Name=\"Missing\"); on.error(Recovery=[output.write(Data=%!data%)])")]
    public async Task DataFirstInABlock_TheStepNamingIt_IsTaken(string step, string answer)
        => await Assert.That(await Taken(step, answer, answer)).IsTrue();

    [Test]
    public async Task DataInTheSecondActionOfABlock_IsTaken()
    {
        const string answer = "[0] condition.if(Left=%x%) { file.read(Path=\"a.txt\"); output.write(Data=%!data%) }";

        await Assert.That(await Taken("if %x% is true, read a.txt and write it out", answer, answer)).IsTrue();
    }

    // the same block written as indented steps: the step's place says it is in one
    [Test]
    public async Task DataFirstInAnIndentedBlock_TheStepNotNamingIt_IsRefused()
    {
        const string test = "condition.if(Left=%x%)";

        var taken = await Taken(["if %x% is true\n    - write out \"a\""],
            [test, "output.write(Data=%!data%)"], [test, "output.write(Data=\"a\")"]);

        await Assert.That(taken).IsFalse().Because("%!data% first in a block holds nothing the step meant");
        // the indented step is saved inside the condition's step, so the whole goal is looked at
        await Assert.That(Steps()!.ToJsonString()).DoesNotContain("\"%!data%\"");
        await Assert.That(_requests[1]).Contains("the step names");
    }

    [Test]
    public async Task DataFirstInAnIndentedBlock_TheStepNamingIt_IsTaken()
    {
        string[] answer = ["condition.if(Left=%x%)", "output.write(Data=%!data%)"];

        await Assert.That(await Taken(["if %x% is true\n    - write out %!data%"], answer, answer)).IsTrue();
        // how it reads in the saved goal, which the refused one above must not hold
        await Assert.That(Steps()!.ToJsonString()).Contains("\"%!data%\"");
    }

    // ── an assert of a written value ──

    [Test]
    [Arguments("assert true is true", "assert.isTrue(Value=true)", "true")]
    [Arguments("assert false is false", "assert.isFalse(Value=false)", "false")]
    [Arguments("assert null is null", "assert.isNull(Value=null)", "null")]
    [Arguments("assert \"a\" is not null", "assert.isNotNull(Value=\"a\")", "\"a\"")]
    public async Task AnAssertOfAValueWrittenInTheStep_IsRefused(string step, string wrong, string value)
    {
        // the second answer says the same by a comparison, which is taken
        var right = $"assert.equals(Expected={value}, Actual={value})";

        await Assert.That(await Taken(step, "[0] " + wrong, "[0] " + right)).IsFalse();
        // refused for the written value: a pick that chooses equals would refuse the first answer too
        await Assert.That(_requests[1]).Contains("written in the step");
        await Assert.That(Steps()![0]!["code"]!.ToJsonString()).Contains("equals");
    }

    [Test]
    [Arguments("assert %x% is true", "[0] assert.isTrue(Value=%x%)")]
    [Arguments("assert %x% is false", "[0] assert.isFalse(Value=%x%)")]
    [Arguments("assert %x% is null", "[0] assert.isNull(Value=%x%)")]
    [Arguments("assert %x% is not null", "[0] assert.isNotNull(Value=%x%)")]
    [Arguments("assert \"a\" equals \"a\"", "[0] assert.equals(Expected=\"a\", Actual=\"a\")")]
    public async Task AnAssertOfAVariable_AndEqualsOfAWrittenValue_AreTaken(string step, string answer)
        => await Assert.That(await Taken(step, answer, answer)).IsTrue();

    // ── a calculation nobody uses ──

    // whether the first answer to a goal of these steps was taken, one [n] line a step
    private async Task<bool> Taken(string[] steps, string[] answer, string[] second)
    {
        Certain(answer, second);
        _answer = [Lines(answer), Lines(second)];
        await Built("Start\n" + string.Concat(steps.Select(step => $"- {step}\n")));
        foreach (var step in Steps()!)
            await Assert.That(step!["error"]).IsNull().Because(step.ToJsonString());
        return _written == 1;

        static string Lines(string[] code) => string.Join("\n", code.Select((line, at) => $"[{at}] {line}"));
    }

    private const string Divide = "math.divide(A=%price%, B=2)";
    private const string Kept = Divide + "; variable.set(Name=%price%, Value=%!data%)";
    private const string Said = "output.write(Data=\"b\")";

    [Test]
    public async Task ACalculationNothingReads_IsRefused_AndTheRefusalSaysSo()
    {
        // the decider offers the set the writer is told to add
        _possible = ["s0_variable.set"];

        var taken = await Taken(["divide %price% by 2", "write out \"b\""], [Divide, Said], [Kept, Said]);

        await Assert.That(taken).IsFalse();
        await Assert.That(_requests[1]).Contains("used by nothing");
        await Assert.That(Steps()![0]!["code"]!.AsArray().Count).IsEqualTo(2);
    }

    // ── 60: the set the refusal asks for ──

    // what the decider is asked about it, in the words of its template
    private const string Changes = "to be different after the step";

    // the decider picked no variable.set for the step: the refusal asks for one, so the decider is asked whether the step
    // changes what that set writes
    [Test]
    public async Task TheSetTheRefusalAsksFor_IsAskedOfTheDecider_AndTakenOnAYes()
    {
        _yesTo = Changes;

        var taken = await Taken(["divide %price% by 2", "write out \"b\""], [Divide, Said], [Kept, Said]);

        await Assert.That(taken).IsFalse();
        await Assert.That(_written).IsEqualTo(2);
        await Assert.That(_says.Any(says => says.Contains("`%price%` " + Changes))).IsTrue();
        await Assert.That(Steps()![0]!["error"]).IsNull();
        await Assert.That(Steps()![0]!["code"]!.AsArray().Count).IsEqualTo(2);
    }

    // "add %price% and %tax%" changes neither: a second answer that sets one of them is refused
    [Test]
    public async Task ASetOfAVariableTheStepOnlyReads_IsAskedOfTheDecider_AndRefusedOnANo()
    {
        const string sum = "math.add(A=%price%, B=%tax%)", into = sum + "; variable.set(Name=%price%, Value=%!data%)";
        Certain([sum, Said], [into, Said]);
        _answer = [$"[0] {sum}\n[1] {Said}", $"[0] {into}\n[1] {Said}"];

        // the writer is left no right answer, so the build ends with that step not fixed
        var built = await Build("Start\n- add %price% and %tax%\n- write out \"b\"\n");

        await built.IsFailure();
        await Assert.That(_says.Any(says => says.Contains("`%price%` " + Changes))).IsTrue();
        await Assert.That(Causes(built.Error!).Any(cause => cause.Message.Contains("changes %price%, which the step only reads"))).IsTrue();
        await Assert.That(Steps()![0]!["error"]).IsNotNull();
        await Assert.That(Steps()![0]!.ToJsonString()).DoesNotContain("\"variable.set");
        await Assert.That(Steps()![0]!["code"]?.ToJsonString() ?? "").DoesNotContain("\"set\"");
    }

    // a set of one the step doesn't name is refused as that alone: the step doesn't read it, so nothing is asked of it
    [Test]
    public async Task ASetOfAVariableTheStepDoesNotName_IsRefusedAsThat_AndNotAsked()
    {
        const string sum = "math.add(A=%price%, B=%tax%)", into = sum + "; variable.set(Name=%result%, Value=%!data%)";
        Certain([sum, Said], [into, Said]);
        _answer = [$"[0] {sum}\n[1] {Said}", $"[0] {into}\n[1] {Said}"];

        var built = await Build("Start\n- add %price% and %tax%\n- write out \"b\"\n");

        await built.IsFailure();
        await Assert.That(Causes(built.Error!).Any(cause => cause.Message.Contains("%result% isn't in the step"))).IsTrue();
        await Assert.That(Causes(built.Error!).Any(cause => cause.Message.Contains("only reads —"))).IsFalse();
        await Assert.That(_says.Any(says => says.Contains(Changes))).IsFalse();
    }

    [Test]
    public async Task ACalculationTheSetAfterItKeeps_IsTaken()
        => await Assert.That(await Taken(["divide %price% by 2", "write out \"b\""], [Kept, Said], [Kept, Said])).IsTrue();

    [Test]
    public async Task ACalculationTheNextStepReads_IsTaken()
    {
        string[] answer = [Divide, "output.write(Data=%!data%)"];

        await Assert.That(await Taken(["divide %price% by 2", "write out %!data%"], answer, answer)).IsTrue();
    }

    [Test]
    public async Task ACalculationThatIsTheGoalsLastStep_IsTaken()
        => await Assert.That(await Taken(["divide %price% by 2"], [Divide], [Divide])).IsTrue();

    [Test]
    public async Task ACalculationBeforeAGoalCall_IsTaken()
    {
        string[] answer = [Divide, "goal.call(Name=\"Missing\")"];

        await Assert.That(await Taken(["divide %price% by 2", "call Missing"], answer, answer)).IsTrue();
    }

    [Test]
    public async Task ACalculationWithItsOwnOnError_IsTaken()
    {
        string[] answer = [Divide + "; on.error(Ignore=true)", Said];

        await Assert.That(await Taken(["divide %price% by 2, on error ignore", "write out \"b\""], answer, answer)).IsTrue();
    }

    [Test]
    public async Task AQuestionNothingReads_IsRefused()
    {
        const string asked = "file.exists(Path=\"a.txt\")";

        _possible = ["s0_variable.set"];

        var taken = await Taken(["check if file 'a.txt' exists, write to %there%", "write out \"b\""],
            [asked, Said], [asked + "; variable.set(Name=%there%, Value=%!data%)", Said]);

        await Assert.That(taken).IsFalse();
        await Assert.That(_requests[1]).Contains("used by nothing");
    }

    [Test]
    [Arguments("save \"x\" to 'a.txt'", "file.save(Path=\"a.txt\", Value=\"x\")")]
    [Arguments("write out \"a\"", "output.write(Data=\"a\")")]
    [Arguments("verify the signature of %order%", "signing.verify(Data=%order%)")]
    [Arguments("sort %people%", "list.query(List=%people%, Query={order: {}})")]
    public async Task WhatIsDoneForMoreThanItsAnswer_IsNeverRefusedForIt(string step, string action)
        => await Assert.That(await Taken([step, "write out \"b\""], [action, Said], [action, Said])).IsTrue();

    // whether the calculation is used isn't known while the step after it has no code, so it is asked again beside that
    // step: never accepted and then refused when nobody can answer
    [Test]
    public async Task ACalculationBeforeAStepTheAnswerLeftOut_IsAskedAgainWithIt_NotYetCalledUnused()
    {
        _possible = ["s0_variable.set"];

        var taken = await Taken(["add 1 to %total%", "write out \"b\""],
            ["math.add(A=%total%, B=1)"],
            ["math.add(A=%total%, B=1); variable.set(Name=%total%, Value=%!data%)", Said]);

        await Assert.That(taken).IsFalse();
        await Assert.That(_written).IsEqualTo(2);
        // not yet known to be unused, so not said to be; the words for that are pinned where it is known
        // (ACalculationNothingReads). Step 0 asked again is what lets the set be added
        await Assert.That(_requests[1]).DoesNotContain("used by nothing");
        await Assert.That(Steps()![0]!["code"]!.AsArray().Count).IsEqualTo(2);
    }

    // ── the key of an on error ──

    // whether the words give a key they don't write is the decider's to say, as for a number not written as digits
    private const string KeyQuestion = "on.error.Key";

    private bool AskedForTheKey => _asked.Any(ids => ids.Any(id => id.Contains(KeyQuestion)));

    [Test]
    public async Task AKeyTheStepSaysInOtherWords_IsAskedOfTheDecider_AndTakenOnAYes()
    {
        const string answer = "[0] file.delete(Path=\"workspace\", Recursive=true); on.error(Key=\"NotFound\", Ignore=true)";
        _yesTo = KeyQuestion;

        await Assert.That(await Taken("delete 'workspace', recursive, ignore if not found", answer, answer)).IsTrue();

        await Assert.That(AskedForTheKey).IsTrue();
        await Assert.That(Steps()![0]!["code"]!.ToJsonString()).Contains("NotFound");
    }

    [Test]
    [Arguments("delete 'workspace', recursive, ignore if not found",
        "[0] file.delete(Path=\"workspace\", Recursive=true); on.error(Key=\"WorkspaceGone\", Ignore=true)",
        "[0] file.delete(Path=\"workspace\", Recursive=true); on.error(Ignore=true)")]
    [Arguments("delete 'workspace', on error call Missing",
        "[0] file.delete(Path=\"workspace\"); on.error(Key=\"NotFound\", Recovery=[goal.call(Name=\"Missing\")])",
        "[0] file.delete(Path=\"workspace\"); on.error(Recovery=[goal.call(Name=\"Missing\")])")]
    public async Task AKeyTheWordsDoNotGive_IsAskedOfTheDecider_AndRefusedOnANo(string step, string wrong, string right)
    {
        await Assert.That(await Taken(step, wrong, right)).IsFalse();

        await Assert.That(AskedForTheKey).IsTrue();
        await Assert.That(_requests[1]).Contains("which the step");
        await Assert.That(Steps()![0]!["code"]!.ToJsonString()).DoesNotContain("Key");
    }

    [Test]
    public async Task AKeyTheStepWrites_MakesNoQuestion()
    {
        const string answer = "[0] file.delete(Path=\"workspace\"); on.error(Key=\"NotFound\", Ignore=true)";

        await Assert.That(await Taken("delete 'workspace', on error key NotFound ignore", answer, answer)).IsTrue();

        await Assert.That(AskedForTheKey).IsFalse();
    }
}
