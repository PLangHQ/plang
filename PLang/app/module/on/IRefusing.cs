namespace app.module.on;

/// <summary>What an event is bound on, when one of its moments takes none on one side: it says why. The step that binds one there
/// is refused, at build where the side is written, and when it runs.</summary>
internal interface IRefusing
{
    /// <summary>Why nothing is bound <paramref name="when"/> (before, or after) its <paramref name="moment"/>; null when it
    /// can be.</summary>
    Error? Refused(string moment, global::app.@event.When when);
}
