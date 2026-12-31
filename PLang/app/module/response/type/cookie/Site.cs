namespace app.module.response.type.cookie;

/// <summary>Whether a browser sends a cookie with a request another site's page makes: <c>lax</c> when the visitor follows
/// a link here, <c>strict</c> never, <c>none</c> always.</summary>
[global::app.Attributes.PlangType("cookie.site"), global::app.Attributes.Choice]
public enum Site
{
    lax,
    strict,
    none,
}
