using System.Threading.Tasks;
using app.module.code;

namespace app.module.assert.code;

/// <summary>What judges an assertion: true when it holds, an AssertionError when it doesn't, any other error when it
/// can't be asked.</summary>
public interface IAssert : ICode
{
    Task<data.@this<global::app.type.item.@bool.@this>> Compare(Compare action);
}
