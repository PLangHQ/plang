namespace app.module.module;

[Action("add", Cacheable = false)]
public partial class Add : IContext
{
    public partial data.@this<global::app.type.item.path.@this> Path { get; init; }
    public partial data.@this<global::app.type.item.text.@this>? Namespace { get; init; }

    // The DLL comes in through the code registry's one door; the actions it brings join the modules.
    public async Task<data.@this> Start()
    {
        var ns = (await Namespace.Value())?.ToString();
        return await Path.Use(path => Context.App.Code.Load(path, Context, (assembly, _) =>
        {
            var count = Context.App.Code.Add(assembly, ns, path);
            return Task.FromResult(Data(new type.module { name = path.Stem.ToString(), actions = count }));
        }));
    }
}
