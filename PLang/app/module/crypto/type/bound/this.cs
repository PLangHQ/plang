namespace app.module.crypto.type.bound;

/// <summary>
/// What a key's math is bound to: a form with its version, and the fields of that form, each after its length in four bytes,
/// the largest first, so no two sets of fields are ever the same bytes. Bytes closed with one open with the same one alone,
/// and a signature over one holds for no other.
/// </summary>
internal sealed class @this
{
    /// <summary>The fields of <paramref name="form"/> (its name and version), in their order.</summary>
    internal @this(string form, params byte[][] fields)
    {
        using var bytes = new System.IO.MemoryStream();
        foreach (var field in (byte[][])[System.Text.Encoding.UTF8.GetBytes(form), .. fields])
        {
            var length = new byte[4];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(length, field.Length);
            bytes.Write(length);
            bytes.Write(field);
        }
        Bytes = bytes.ToArray();
    }

    /// <summary>The form and its fields as one run of bytes.</summary>
    internal byte[] Bytes { get; }
}
