namespace app.module.response;

/// <summary><c>redirect to "/login"</c> — the browser is sent to another address (302). The goal goes on after it.</summary>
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
        return await global::app.module.webserver.type.request.@this.Use(Context,
            request => request.Head(302, [new("Location", location)], Context));
    }
}
