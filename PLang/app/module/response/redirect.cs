namespace app.module.response;

/// <summary><c>redirect to "/login"</c> — the browser is sent to another address (302), and the request's
/// goal ends there: no step after it runs, and said before the request, the page's goal never starts.</summary>
[Action("redirect", Cacheable = false)]
public partial class Redirect : IContext
{
    /// <summary>The address the browser is sent to.</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.text.@this> Url { get; init; }

    public async Task<data.@this> Start()
    {
        var url = await global::app.View.Send.Text(Url, Context);
        if (string.IsNullOrWhiteSpace(url) || url.Any(char.IsControl))
            return Context.Error(new global::app.error.@this("the address to redirect to is empty, or has a line break in it", "RedirectRefused", 400));
        // a header holds ascii: any other character goes as an address writes it (é is %C3%A9)
        var location = string.Concat(url.EnumerateRunes().Select(rune => rune.Value is > ' ' and <= '~' ? rune.ToString() : System.Uri.EscapeDataString(rune.ToString())));
        var result = await global::app.module.webserver.type.request.@this.Use(Context, request => request.Redirect(location, Context));
        if (!result.Success) return result;
        // a return out of every goal, and what cancels the event it is said in
        (result.Returned, result.ReturnDepth, result.Handled) = (true, int.MaxValue, true);
        return result;
    }
}
