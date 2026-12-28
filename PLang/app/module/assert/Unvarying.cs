namespace app.module.assert;

/// <summary>An assert of a value written in the step: it answers the same in every run, so it checks nothing the program
/// does. The build refuses the step with it.</summary>
public sealed class Unvarying(string assert) : global::app.error.@this(
    $"assert.{assert} is of a value written in the step, so it answers the same in every run: assert the variable the step "
    + "names, or compare two values with assert.equals(Expected, Actual)", "AssertUnvarying", 400);
