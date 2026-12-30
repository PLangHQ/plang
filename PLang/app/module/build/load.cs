using app.module.build.code;

namespace app.module.build;

[Action("load")]
public partial class load : IContext
{
    [Code]
    public partial IBuilder Builder { get; }

    public async Task<data.@this> Start() => await Builder.Load(this);
}
