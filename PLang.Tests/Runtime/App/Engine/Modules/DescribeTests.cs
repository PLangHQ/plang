using app.type.item.variable;

namespace PLang.Tests.App.Modules;

public class DescribeTests
{
    [Test]
    public async Task Describe_DataWrappedProperty_ShowsInnerTypeName()
    {
        var app = global::PLang.Tests.Root.App("/test").Testing();
        app.module.Register("testmod", "datapath", typeof(FakeDataPathAction));

        var action = app.Module("testmod")["datapath"];
        await Assert.That(action).IsNotNull();

        var pathParam = action!.Property.First(r => r.Name == "Path");
        await Assert.That(pathParam.Type.Name).IsEqualTo("path");
    }
}

// Fake action with Data<T> wrapped property
[global::app.module.Action("datapath")]
public partial class FakeDataPathAction : global::app.module.IContext
{
    public partial global::app.data.@this<global::app.type.item.path.@this> Path { get; init; }

    public Task<Data> Start() => Task.FromResult(Path.Context.Ok());
}
