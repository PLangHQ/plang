namespace app.module.signing.type;

/// <summary>What a read does with the nonce of a signature that arrived: counts it, so the same signed thing read again
/// is a replay, or ignores it, for a signed file the program reads more than once.</summary>
[global::app.Attributes.PlangType("nonce"), global::app.Attributes.Choice]
public enum nonce
{
    count,
    ignore,
}
