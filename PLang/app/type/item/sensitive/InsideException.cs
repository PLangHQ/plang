namespace app.type.item.sensitive;

/// <summary>
/// A secret met where its characters would be used, in a write that uses the value (<see cref="global::app.View.Use"/>)
/// or by who asks a value's letters: the step stops. Each value it passes out through adds where the secret was held in
/// it, so the error names the field: <c>users[0].password</c>. A step that knows the variable it was given adds its name
/// (<see cref="Of"/>): <c>form.users[0].password</c>.
/// </summary>
internal sealed class InsideException : global::app.error.AppException
{
    // where the secret is in the value being written; empty: the value is the secret
    private readonly string _path;

    public InsideException() : this("") { }

    private InsideException(string path)
        : base(path.Length == 0
                ? $"the value is a secret, and this step would use it as {@this.Mask}: a secret answers only whether it is empty and whether it is equal"
                : $"{path} is a secret, and this step can't use a value that holds one",
            "SecretInside", 400) => _path = path;

    /// <summary>Where the secret is (<c>form.users[0].password</c>); empty when the value is the secret.</summary>
    internal string Path => _path;

    /// <summary>The value is the secret, with nothing around it.</summary>
    internal bool IsWhole => _path.Length == 0;

    /// <summary>The secret, held under <paramref name="name"/> (a key, a member, <c>[0]</c>, <c>!property</c>).</summary>
    public InsideException Under(string name) => new(_path.Length == 0 || _path[0] is '[' or '!' ? name + _path : $"{name}.{_path}");

    /// <summary>The secret, inside the value <paramref name="name"/> names; a value that is the secret has nothing to
    /// name inside it, and one with no name adds none.</summary>
    public InsideException Of(string name) => IsWhole || name.Length == 0 ? this : Under(name);
}
