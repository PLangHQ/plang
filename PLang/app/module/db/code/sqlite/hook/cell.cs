using System.Runtime.InteropServices;
using SQLitePCL;

namespace app.module.db.code.sqlite.hook;

/// <summary>A value of the row SQLite is telling of, in <paramref name="database"/>, its own connection: as the row will be when
/// it <paramref name="isNew"/>, else as it is. It is there as long as SQLite waits for the answer.</summary>
internal sealed class cell(IntPtr database, bool isNew) : statement.cell.@this
{
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern int sqlite3_preupdate_old(IntPtr database, int at, out IntPtr value);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern int sqlite3_preupdate_new(IntPtr database, int at, out IntPtr value);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern int sqlite3_value_type(IntPtr value);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern long sqlite3_value_int64(IntPtr value);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern double sqlite3_value_double(IntPtr value);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr sqlite3_value_text(IntPtr value);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr sqlite3_value_blob(IntPtr value);
    [DllImport("e_sqlite3", CallingConvention = CallingConvention.Cdecl)] private static extern int sqlite3_value_bytes(IntPtr value);

    private IntPtr _value;

    internal override void Move(int at)
    {
        var code = isNew ? sqlite3_preupdate_new(database, at, out _value) : sqlite3_preupdate_old(database, at, out _value);
        if (code != raw.SQLITE_OK) throw new global::app.error.AppException(new connection.fault.@this(code, null).Error);
    }

    internal override int Code => sqlite3_value_type(_value);

    internal override long Whole => sqlite3_value_int64(_value);

    internal override double Fraction => sqlite3_value_double(_value);

    // the text is asked for first: it is in UTF-8, and as long as it is said to be, only then
    internal override string Text => Marshal.PtrToStringUTF8(sqlite3_value_text(_value), sqlite3_value_bytes(_value));

    internal override ReadOnlySpan<byte> Letters => Copy(sqlite3_value_text(_value));

    internal override ReadOnlySpan<byte> Bytes => Copy(sqlite3_value_blob(_value));

    private byte[] Copy(IntPtr start)
    {
        var bytes = new byte[sqlite3_value_bytes(_value)];
        if (bytes.Length > 0) Marshal.Copy(start, bytes, 0, bytes.Length);
        return bytes;
    }
}
