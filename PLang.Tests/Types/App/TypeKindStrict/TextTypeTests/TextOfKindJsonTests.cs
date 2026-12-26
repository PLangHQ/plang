using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TextType = global::app.type.item.text.@this;

namespace PLang.Tests.App.TypeKindStrict.TextTypeTests;

// text-of-kind-json is retired (decision 773: json is item's kind, not text's) — a json value is {item, json},
// covered by JsonParsesOnceTests / JsonArrayForeachTests / JsonMalformedMaterializeFailedTests. What stays here
// is the plain-text case: a plain text (no kind) is not navigable.
public class TextOfKindJsonTests
{
    [Test] public async Task APlainText_StillCantBeNavigated()
    {
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        var data = new global::app.data.@this("x", app.actor.list.User.Context.Text("{\"a\": 1}"), context: app.actor.list.User.Context);

        var a = await data.Get("a");

        // not parsed: `a` isn't there
        await a.IsSuccess();
        await Assert.That(a.IsInitialized).IsFalse();
    }
}
