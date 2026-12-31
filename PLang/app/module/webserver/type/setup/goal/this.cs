namespace app.module.webserver.type.setup.goal;

/// <summary>A goal a web server's setup stands on, as it was when it was last asked about.</summary>
internal abstract class @this
{
    /// <summary>Whether it is another than it was; from then on it is as it is now.</summary>
    internal abstract System.Threading.Tasks.Task<bool> IsChanged();

    /// <summary>Why it can't be read, as it was last asked about; null when it can.</summary>
    internal global::app.error.@this? Unread { get; private protected set; }
}
