namespace app.module.timer;

/// <summary>
/// Stops a previously started timer and returns the elapsed <see cref="TimeSpan"/>.
/// If Name is omitted, ends the most recently started timer. Returns a
/// <see cref="app.error.ValidationError"/> if no timer has been started or the
/// named timer is unknown.
/// </summary>
[Action("end", Cacheable = false)]
public partial class End : IContext, IStatic
{
    public partial data.@this<global::app.type.item.text.@this>? Name { get; init; }

    public async Task<data.@this<global::app.type.item.duration.@this>> Start()
    {
        // If no name given, use the last started timer
        var key = (await Name.Value())?.Clr<string>();
        if (key == null)
        {
            if (!Static.TryGetValue("__last__", out var lastObj) || lastObj is not string lastKey)
                return Context.Error<global::app.type.item.duration.@this>(
                    new app.error.ValidationError("No timer has been started"));
            key = lastKey;
        }

        if (!Static.TryGetValue(key, out var entryObj) || entryObj is not TimerEntry entry)
            return Context.Error<global::app.type.item.duration.@this>(
                new app.error.ValidationError($"Timer '{key}' was not started"));

        var elapsed = DateTimeOffset.UtcNow - entry.StartedAt;
        Static.TryRemove(key, out _);
        return Context.Ok<global::app.type.item.duration.@this>(elapsed);
    }
}
