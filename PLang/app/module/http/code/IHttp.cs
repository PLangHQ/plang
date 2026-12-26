using app.module.code;

namespace app.module.http.code;

/// <summary>
/// HTTP provider interface. Actions pass themselves — provider owns all behavior.
/// Swappable via app.Code.
/// </summary>
public interface IHttp : ICode, IDisposable
{
    Task<data.@this> Send(request action);
    Task<data.@this> Download(download action);
    Task<data.@this> Upload(upload action);
}
