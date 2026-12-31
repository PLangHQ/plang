namespace app.module.route.type.address.segment.folder;

/// <summary><c>**</c> in an address: the folder it stands in and all under it.</summary>
internal sealed class @this : segment.@this
{
    internal override int Rank => 5;

    internal override bool IsMany => true;

    internal override bool Takes(string name, List<global::app.data.@this> given, global::app.actor.context.@this context) => true;

    internal override bool Covers(string name) => true;

    internal override bool IsSame(segment.@this other) => other is @this;
}
