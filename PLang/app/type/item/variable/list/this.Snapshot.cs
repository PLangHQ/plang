namespace app.type.item.variable.list;

public partial class @this
{
    /// <summary>
    /// The variables a program holds, each the Data whole (name, value, type, properties) under its name — what a snapshot
    /// keeps of this memory. The !-prefixed infrastructure variables (!app, !filesystem, !error, …) are left out; the
    /// system's (Now, MyIdentity, …) are asked at each read and are never rows. Under the store's key, the truth: one Data held under two names is held under both. Set, each comes back as it was
    /// saved, born again in this memory's context so it answers as this actor: a restore is no program's set, so nothing
    /// bound on a set runs.
    /// </summary>
    [global::app.Snapshot]
    public global::app.type.item.dict.@this row
    {
        get
        {
            var dict = new global::app.type.item.dict.@this(_context.App.type.list[typeof(global::app.type.item.dict.@this)]);
            foreach (var (name, variable) in _variables)
            {
                if (IsSystem(name)) continue;
                dict = dict.Set(name, variable);
            }
            return dict;
        }
        private set
        {
            foreach (var variable in value.Rows(_context)) Bind(variable.Name, variable.Copy(_context));
        }
    }
}
