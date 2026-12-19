namespace PLang.Tests.Shared;

/// <summary>A value written as the command line writes a flag (<c>--&lt;path&gt;=&lt;value&gt;</c>): read by the line, then
/// each path it gives written on the app through the door a <c>set</c> step uses (<c>%!app.&lt;path&gt;%</c>). A refusal is
/// the answer.</summary>
public static class SettingFlagExtensions
{
    public static async Task<global::app.data.@this> Flag(this global::app.actor.setting.@this store, string path, object? value,
        global::app.actor.context.@this context)
    {
        var line = new global::app.module.line.@this([$"--{path}={System.Text.Json.JsonSerializer.Serialize(value)}"]);
        var setting = line.Setting(context);
        global::app.data.@this written = context.Ok();
        foreach (var name in setting.KeyNames)
        {
            var parser = new global::app.type.item.variable.parser.@this(
                $"%!{(name.StartsWith("app.", StringComparison.OrdinalIgnoreCase) ? name : "app." + name)}%", context.App.type.list);
            if (parser.Whole is not { } variable) return context.Error(parser.Error[0]);
            written = await variable.Set(setting.Get(name, context)!, context);
            if (!written.Success) return written;
        }
        return written;
    }
}
