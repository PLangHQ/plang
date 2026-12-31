namespace app.module.on;

/// <summary>What the path of an event goes through that knows, at build too, what there is: a name it answers an error for is
/// there at no run, so no event can be bound by it. A step that says one is refused, at build and when it runs.</summary>
internal interface IRefusing
{
    /// <summary>Why nothing is bound <paramref name="when"/> (before, or after) its <paramref name="moment"/>; null when it
    /// can be.</summary>
    Error? Refused(string moment, global::app.@event.When when) => null;
}
