namespace app.module.response;

/// <summary>
/// <c>set response status 201</c>, <c>set response header "X" to "y"</c> — what the web server's answer goes with, said
/// before anything is written out.
/// </summary>
[Action("set", Cacheable = false)]
public partial class Set : IContext
{
    /// <summary>The answer's status.</summary>
    public partial data.@this<global::app.type.item.status.@this>? Status { get; init; }

    /// <summary>The answer's headers, each its name and value.</summary>
    public partial data.@this<global::app.type.item.dict.@this>? Header { get; init; }

    public async Task<data.@this> Start()
    {
        var status = Status == null ? null : await Status.Value();
        var headers = new List<KeyValuePair<string, string>>();
        if (Header != null && await Header.Given() is not null)
        {
            var (header, send) = await global::app.View.Send.Option(Header, Context);
            if (header != null)
            {
                var dict = header.As<global::app.type.item.dict.@this>();
                if (await dict.Value() is not { } named) return Context.Error(dict.Error!);
                foreach (var entry in named.Entries(Context))
                    headers.Add(new(entry.Name, await send.Text(entry, Context) ?? ""));
            }
        }
        return await global::app.module.webserver.type.request.@this.Use(Context,
            request => request.Head(status?.Code.ToInt32(), headers, Context));
    }
}
