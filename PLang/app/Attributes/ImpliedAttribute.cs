namespace app.Attributes;

/// <summary>
/// A step may give this property's text in other words than the text itself: <c>ignore if not found</c> gives
/// <c>on.error</c>'s <c>Key</c> the value <c>NotFound</c>. A text the code writes here that the step's words don't hold
/// is asked of the decider, and refused only when it says no; in any other property it is refused as invented. The
/// builder asks the property (<c>property.IsImplied</c>), never the handler.
/// </summary>
[System.AttributeUsage(System.AttributeTargets.Property)]
public sealed class ImpliedAttribute : System.Attribute
{
}
