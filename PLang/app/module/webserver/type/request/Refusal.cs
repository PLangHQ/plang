namespace app.module.webserver.type.request;

/// <summary>Why something a visitor sent can't be taken: the visitor's error, whoever reads it and whenever, so it answers
/// with its own status.</summary>
internal sealed class Refusal(string message, string key = "RequestUnreadable", int status = 400) : global::app.error.@this(message, key, status);
