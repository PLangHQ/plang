namespace app.module.db.code.sqlite.statement.cell;

/// <summary>
/// One value as SQLite holds it: in the row a statement stands on (<see cref="statement"/>), or in a row it tells of as it is
/// written (<see cref="hook.cell"/>). A column reads it from here, so what a value is read as is the same wherever it came
/// from. It is moved from one column to the next, and holds nothing itself.
/// </summary>
internal abstract class @this
{
    /// <summary>From now on it is the value of the column at <paramref name="at"/>.</summary>
    internal abstract void Move(int at);

    /// <summary>What SQLite holds there: one of its codes (<c>SQLITE_INTEGER</c>).</summary>
    internal abstract int Code { get; }

    /// <summary>The whole number there.</summary>
    internal abstract long Whole { get; }

    /// <summary>The number with a fraction there; a whole one is made one.</summary>
    internal abstract double Fraction { get; }

    /// <summary>The text there.</summary>
    internal abstract string Text { get; }

    /// <summary>The text there, in UTF-8; there until the cell is moved.</summary>
    internal abstract ReadOnlySpan<byte> Letters { get; }

    /// <summary>The bytes there; there until the cell is moved.</summary>
    internal abstract ReadOnlySpan<byte> Bytes { get; }
}
