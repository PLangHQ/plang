namespace app.module.test;

/// <summary>
/// A test action asked while the app is not testing: it has no tests (<c>%!app.test%</c> holds nothing until a write
/// makes it). Its key is <c>NotTesting</c>.
/// </summary>
public sealed class NotTesting : global::app.error.ServiceError
{
    public NotTesting()
        : base("the app is not testing, so it holds no tests: run it with --test, or write %!app.test.enabled% = true", "NotTesting", 400) { }
}
