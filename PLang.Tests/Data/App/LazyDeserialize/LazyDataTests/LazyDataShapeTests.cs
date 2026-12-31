using System.Linq;
using System.Reflection;
using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using data = global::app.data.@this;

namespace PLang.Tests.App.LazyDeserialize.LazyDataTests;

// Stage 3 adds a raw backing slot to Data and materialises through the
// reader registry on first touch.
public class LazyDataShapeTests : System.IAsyncDisposable
{
    private readonly global::app.@this _app = global::PLang.Tests.Parent.App("/tmp/LazyDataShapeTests-" + System.Guid.NewGuid().ToString("N")[..6]).Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await _app.DisposeAsync();

    // Independent #4 companion — a serialized Data has no `raw` key; the wire
    // shape stays Data's own four fields.
    [Test] public async Task Data_RawField_NotPickedUpByRendererNormalize()
    {
        var d = _app.Ok("hello");
        d.Name = "greeting";
        var json = (await _app.actor.list.User.Context.Format("application/plang").Serialize(d, _app.actor.list.User.Context).Value())!.Clr<string>()!;
        await Assert.That(json.Contains("\"raw\"")).IsFalse();
        await Assert.That(json.Contains("\"_raw\"")).IsFalse();
    }

    // A Data takes no factory: what loads late is the type's to say.
    [Test] public async Task Data_TakesNoValueFactory()
    {
        var factoryOverload = typeof(data).GetMethods()
            .FirstOrDefault(m => m.Name == "SetValue"
                && m.GetParameters() is [{ ParameterType.IsGenericType: true } p]
                && p.ParameterType.GetGenericTypeDefinition() == typeof(System.Func<>));
        await Assert.That(factoryOverload).IsNull();
    }
}
