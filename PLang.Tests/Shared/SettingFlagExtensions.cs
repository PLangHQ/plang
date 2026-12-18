namespace PLang.Tests.Shared;

/// <summary>A value written as the command line writes a flag (<c>--&lt;path&gt;=&lt;value&gt;</c>): the start it is read
/// into checks it, it is written into the store, and the answer is where each value it set is kept. A refusal is the
/// answer, and nothing is written.</summary>
public static class SettingFlagExtensions
{
    public static async Task<global::app.data.@this> Flag(this global::app.actor.setting.@this store, string path, object? value,
        global::app.actor.context.@this context)
    {
        var start = new global::app.module.start(context.App.filesystem.root, new global::app.module.line.@this([$"--{path}={System.Text.Json.JsonSerializer.Serialize(value)}"], context), context);
        var values = await start.Values(store, context);
        if (!values.Success) return values;
        foreach (var entry in (await values.Value())!.Entries(context)) store.Set(entry.Name, entry);
        return values;
    }
}
