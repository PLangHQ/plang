namespace app.type.item.sensitive;

/// <summary>
/// A secret met in a write that uses the value (<see cref="global::app.View.Use"/>): the write stops. Each value it passes
/// out through adds where the secret was held in it, so the error names the field: <c>form.users[0].password</c>.
/// </summary>
internal sealed class InsideException : global::app.error.AppException
{
    // where the secret is in the value being written; empty: the value is the secret
    private readonly string _path;

    public InsideException() : this("") { }

    private InsideException(string path)
        : base(path.Length == 0
                ? $"the value is a secret, and this step would use it as {@this.Mask}"
                : $"{path} is a secret, name it by itself",
            "SecretInside", 400) => _path = path;

    /// <summary>The secret, held under <paramref name="name"/> (a key, a member, <c>[0]</c>, <c>!property</c>).</summary>
    public InsideException Under(string name) => new(_path.Length == 0 || _path[0] is '[' or '!' ? name + _path : $"{name}.{_path}");

    /// <summary>The secret, inside the value <paramref name="name"/> names; a value that is the secret has nothing to
    /// name inside it.</summary>
    public InsideException Of(string name) => _path.Length == 0 ? this : Under(name);
}
