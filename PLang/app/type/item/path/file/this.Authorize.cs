using app.data;
using Place = global::app.type.item.path.file.place.@this;
using Verb = global::app.type.item.path.verb;

namespace app.type.item.path.file;

public partial class @this
{
    /// <summary>The gate's yes for a file is the place it judged, what the disk's methods are handed.</summary>
    private protected override async Task<data.@this> Authorize(Verb verb, global::app.type.item.path.@this? place, actor.context.@this context, bool named = false)
        => await (await base.Authorize(verb, place, context, named)).Use<@this>(at =>
            Task.FromResult<data.@this>(context.Ok<global::app.type.item.path.@this>(new Place(at, this, verb))));

    /// <summary>The app may do at <paramref name="at"/>, where this entry of the folder <paramref name="top"/> lands or is,
    /// what it may in that folder: the folder's yes covers what is under it, and one that a link leads out of it, or one in
    /// an app's stores, goes through the gate itself.</summary>
    private Task<data.@this> Authorize(Place top, global::app.type.item.path.@this? at, actor.context.@this context)
        => at is @this file && top.Under(file, context.Filesystem) is { } place
            ? Task.FromResult<data.@this>(context.Ok<global::app.type.item.path.@this>(place))
            : Authorize(top.Verb, at, context);
}
