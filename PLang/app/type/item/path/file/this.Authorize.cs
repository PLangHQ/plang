using app.data;
using Place = global::app.type.item.path.file.place.@this;
using Verb = global::app.type.item.path.verb;

namespace app.type.item.path.file;

public partial class @this
{
    /// <summary>The gate's yes for a file is the place it judged, what the disk's methods are handed.</summary>
    private protected override async Task<data.@this> Authorize(Verb verb, global::app.type.item.path.@this? place, actor.context.@this context, bool named = false)
    {
        var answer = await base.Authorize(verb, place, context, named);
        if (!answer.Success || answer.Exits) return answer;
        return context.Ok<global::app.type.item.path.@this>(new Place((@this)place!, this, verb));
    }

    /// <summary>The app may do at <paramref name="at"/>, where this entry of the folder <paramref name="top"/> lands or is,
    /// what it may in that folder: the folder's yes covers what is under it, and one that a link leads out of it, or one in
    /// an app's stores, goes through the gate itself.</summary>
    private Task<data.@this> Authorize(Place top, global::app.type.item.path.@this? at, actor.context.@this context)
        => at is @this file && top.Under(file, context.Filesystem) is { } place
            ? Task.FromResult<data.@this>(context.Ok<global::app.type.item.path.@this>(place))
            : Authorize(top.Verb, at, context);

    // What touch answers at the place in allowed, the gate's answer; a refusal, or a question that waits, as it is. What the
    // disk says there is an answer too: that the place moved since it was allowed, or why the OS didn't do it, which names
    // where it was done, so the path as it is written goes before it.
    private async Task<data.@this> Touch(data.@this allowed, Func<Place, Task<data.@this>> touch, actor.context.@this context)
    {
        if (!allowed.Success || allowed.Exits) return allowed;
        var place = (Place)allowed.Peek();
        try { return await touch(place); }
        catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
        catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException)
        {
            return context.Error(new global::app.error.ServiceError($"{Raw}: {ex.Message}", "IOError", 500));
        }
    }
}
