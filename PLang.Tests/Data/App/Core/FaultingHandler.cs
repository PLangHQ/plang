// A generated action for EngineTests: it reads its option, then ends in a C# fault.

namespace app.module.faulty;

[global::app.module.Action("blow")]
public partial class Blow : global::app.module.IContext
{
    public partial global::app.data.@this<global::app.type.item.text.@this> Reason { get; init; }

    public async Task<global::app.data.@this> Start()
        => throw new InvalidOperationException($"boom {await Reason.Value()}");
}
