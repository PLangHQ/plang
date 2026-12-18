namespace app.type.item.setting;

/// <summary>A setting that is a mode as well: switched on by its word alone on the command line (<c>--debug</c>), on or
/// off. The setting answers its word and what a value given to the word meant instead.</summary>
internal interface IMode
{
    /// <summary>The word that switches it on (<c>debug</c>).</summary>
    string Word { get; }

    /// <summary>What <c>--word=value</c> meant, written the way that says it (<c>--debug.setting.goal=value</c>), the
    /// setting's options read from <paramref name="store"/>.</summary>
    string Meant(global::app.type.item.@this value, global::app.actor.setting.@this store);
}
