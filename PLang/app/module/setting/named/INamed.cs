namespace app.module.setting.named;

/// <summary>What a setting of named things (<see cref="this{T}"/>) asks of each one it holds: what the app calls it, and
/// the same one called something else. Which one it is, its own equality says, never its name.</summary>
public interface INamed<T> where T : INamed<T>
{
    /// <summary>What the app calls it.</summary>
    string Name { get; }

    /// <summary>The same one, called <paramref name="name"/>: a copy, so whoever holds this one keeps its name.</summary>
    T Rename(string name);
}
