namespace app.module.http.code;

/// <summary>
/// What an exchange's exception is, as an http action answers it: a timeout (408), the transport's refusal (its
/// status), a broken stream (IOError, 500), content that isn't what it says (400). The action fails with it, and a
/// body cut short carries it in its last progress report.
/// </summary>
internal sealed class failure : global::app.error.ServiceError
{
    public failure(Exception ex) : this(ex, ex.Message) { }

    /// <summary>The transport's refusal of a request whose url holds a secret, as <paramref name="shown"/> shows it: the
    /// exception's own words name the host, which may be the secret's.</summary>
    public failure(System.Net.Http.HttpRequestException ex, string shown)
        : this((Exception)ex, $"the request to {shown} failed: {ex.HttpRequestError}") { }

    private failure(Exception ex, string message) : this(message, ex switch
    {
        TaskCanceledException => ("Timeout", 408),
        System.Net.Http.HttpRequestException hre => ("HttpError", (int)(hre.StatusCode ?? 0)),
        IOException or UnauthorizedAccessException => ("IOError", 500),
        FormatException => ("InvalidContent", 400),
        _ => ("HttpError", 500),
    }) { }

    private failure(string message, (string key, int status) of) : base(message, of.key, of.status) { }
}
