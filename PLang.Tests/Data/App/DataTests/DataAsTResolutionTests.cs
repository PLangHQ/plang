namespace PLang.Tests.App.DataTests;

// Contract tests for Data.Value<T>(): the value behind a Data as the type asked, %var% resolved through the Data's
// context. Every ask resolves anew; a Data keeps no resolved value of a template.

public class DataAsTResolutionTests
{
    private global::app.@this _app = null!;

    [Before(Test)]
    public void Setup() => _app = global::PLang.Tests.Parent.App("/app").Testing();

    [After(Test)]
    public async Task TearDown() { await _app.DisposeAsync(); }

    // Value is T already (boxed) but Data is not typed: answered as it is.
    [Test]
    public async Task AsT_ValueAlreadyT_FastPathWrap()
    {
        var data = new Data("count", 42, context: _app.actor.list.User.Context);
        var result = await data.Value<global::app.type.item.number.@this>();
        await Assert.That(result?.ToString()).IsEqualTo("42");
    }

    // Value is "%name%" (full match), the variable's value is T: that value.
    [Test]
    public async Task AsT_FullVarMatch_ReturnsVariableValue()
    {
        await _app.actor.list.User.Context.Variable.Set("path", "/tmp/x.txt");
        var data = PLang.Tests.Shared.Make.Built(_app.actor.list.User.Context, "p", "%path%");

        var result = await data.Value<global::app.type.item.text.@this>();

        await data.IsSuccess();
        await Assert.That(result?.ToString()).IsEqualTo("/tmp/x.txt");
    }

    // Value is "%name%" but no variable "name": no value, not an exception.
    [Test]
    public async Task AsT_FullVarMatch_MissingVariable_ReturnsErrorOrNotFound()
    {
        var data = PLang.Tests.Shared.Make.Built(_app.actor.list.User.Context, "p", "%missing%");

        var result = await data.Value<global::app.type.item.text.@this>();

        await Assert.That(result).IsNull();
    }

    // Value is "Hello %name%" (partial): interpolated.
    [Test]
    public async Task AsT_Interpolation_CallsResolve()
    {
        await _app.actor.list.User.Context.Variable.Set("name", "world");
        var data = PLang.Tests.Shared.Make.Built(_app.actor.list.User.Context, "greeting", "Hello %name%");

        var result = await data.Value<global::app.type.item.text.@this>();

        await Assert.That(result?.ToString()).IsEqualTo("Hello world");
    }

    // A list with nested %var% strings: walked, substituted, typed.
    [Test]
    public async Task AsT_ListWithNestedVars_DeepResolvesAndTypes()
    {
        await _app.actor.list.User.Context.Variable.Set("greeting", "hello");
        var raw = new List<object?> { "%greeting%", "world" };
        var data = TemplateStamp.Container("list", raw, _app.actor.list.User.Context);

        var result = await data.Value<global::app.type.item.list.@this<global::app.type.item.text.@this>>();

        await Assert.That(result).IsNotNull();
        var items = result!.Clr<List<string>>()!;
        await Assert.That((items[0])?.ToString()).IsEqualTo("hello");
        await Assert.That((items[1])?.ToString()).IsEqualTo("world");
    }

    // A dict with %var% in its values: walked, substituted.
    [Test]
    public async Task AsT_DictWithNestedVars_DeepResolvesAndTypes()
    {
        await _app.actor.list.User.Context.Variable.Set("prompt", "You are a compiler");
        var raw = new Dictionary<string, object?> { ["role"] = "system", ["content"] = "%prompt%" };
        var data = TemplateStamp.Container("dict", raw, _app.actor.list.User.Context);

        var result = await data.Value<global::app.type.item.dict.@this>();

        await Assert.That(result).IsNotNull();
        var dict = result!.Clr<Dictionary<string, object?>>()!;
        await Assert.That((dict["content"])?.ToString()).IsEqualTo("You are a compiler");
    }

    // A text asked as a path: a path.
    [Test]
    public async Task AsT_TypeWithStaticResolve_StringValue_DispatchesToResolve()
    {
        var data = new Data("file", "subdir/file.txt", context: _app.actor.list.User.Context);

        var result = await data.Value<global::app.type.item.path.@this>();

        await Assert.That(result).IsNotNull();
    }

    // A value that can't be the type: no value, and the asked Data holds the error.
    [Test]
    public async Task AsT_ConversionFailure_ReturnsFromError()
    {
        var data = new Data("count", "not-a-number", context: _app.actor.list.User.Context);

        var result = await data.Value<global::app.type.item.number.@this>();

        await Assert.That(result).IsNull();
        await data.IsFailure();
        await Assert.That(data.Error).IsNotNull();
    }

    // Two asks with the variable changed between: resolved each time.
    [Test]
    public async Task AsT_CalledTwice_FreshResolutionEachCall()
    {
        await _app.actor.list.User.Context.Variable.Set("x", "first");
        var data = PLang.Tests.Shared.Make.Built(_app.actor.list.User.Context, "v", "%x%");

        var first = await data.Value<global::app.type.item.text.@this>();
        await Assert.That(first?.ToString()).IsEqualTo("first");

        await _app.actor.list.User.Context.Variable.Set("x", "second");
        var second = await data.Value<global::app.type.item.text.@this>();
        await Assert.That(second?.ToString()).IsEqualTo("second");

        // Two distinct instances — neither is a cache.
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
    }

    // After the ask, the Data's own value is unchanged (raw preserved).
    [Test]
    public async Task AsT_DoesNotMutateOriginalDataValue()
    {
        await _app.actor.list.User.Context.Variable.Set("x", "resolved");
        var data = PLang.Tests.Shared.Make.Built(_app.actor.list.User.Context, "v", "%x%");

        var resolved = await data.Value<global::app.type.item.text.@this>();
        await Assert.That(resolved?.ToString()).IsEqualTo("resolved");

        // The original is not mutated — the source form is intact (Peek never
        // renders). Value() on a stamped template renders live by design.
        await Assert.That(data.Peek()?.ToString()).IsEqualTo("%x%");
    }

    // Stored values are values, not expressions. A stored string that happens to match
    // %var% syntax is opaque payload — reading it returns the bytes verbatim, no chain
    // resolution. Matches mainstream language assignment semantics (C, Python, JS, C#).
    // No "cycle" can form because no recursion fires.
    [Test]
    public async Task AsT_StoredFullVarRef_ReturnedVerbatim_NoChain()
    {
        await _app.actor.list.User.Context.Variable.Set("a", "%b%");
        await _app.actor.list.User.Context.Variable.Set("b", "%a%");
        var data = PLang.Tests.Shared.Make.Built(_app.actor.list.User.Context, "ref", "%a%");

        var result = await data.Value<global::app.type.item.text.@this>();

        await data.IsSuccess();
        await Assert.That(result?.ToString()).IsEqualTo("%b%");
    }

    // Self-referencing stored value — same rule. %x% holds the bytes "%x%"; reading
    // returns "%x%". The PLang chain that would build this state via `set` would
    // eagerly evaluate and never reach a self-loop; this test proves the read path
    // is robust even when the store is poked directly.
    [Test]
    public async Task AsT_StoredSelfRef_ReturnedVerbatim()
    {
        await _app.actor.list.User.Context.Variable.Set("x", "%x%");
        var data = PLang.Tests.Shared.Make.Built(_app.actor.list.User.Context, "ref", "%x%");

        var result = await data.Value<global::app.type.item.text.@this>();

        await data.IsSuccess();
        await Assert.That(result?.ToString()).IsEqualTo("%x%");
    }

    // Partial-match interpolation fires once over the slot's literal text, then stops.
    // %var% references that come in via the substituted value are payload — not expressions.
    // Here %x% holds "%x%": Variables.Resolve replaces %x% with "%x%", yielding "hello %x%",
    // and the result is final.
    [Test]
    public async Task AsT_PartialMatchInterpolatesOncesThenStops()
    {
        await _app.actor.list.User.Context.Variable.Set("x", "%x%");
        var data = PLang.Tests.Shared.Make.Built(_app.actor.list.User.Context, "greeting", "hello %x%");

        var result = await data.Value<global::app.type.item.text.@this>();

        await data.IsSuccess();
        await Assert.That(result?.ToString()).IsEqualTo("hello %x%");
    }

    // Stored value is "X-%b%" — a string with embedded %var% text. The read returns it
    // verbatim. No "expanding cycle" can form because no recursion fires on the substituted
    // bytes. (Why this matters for the builder: render-template output is exactly this
    // shape — literal source text with embedded %var% — and used to blow up the LLM prompt
    // by getting re-resolved against the builder's scope.)
    [Test]
    public async Task AsT_StoredVarRefWithSurroundingText_NotReResolved()
    {
        await _app.actor.list.User.Context.Variable.Set("a", "X-%b%");
        await _app.actor.list.User.Context.Variable.Set("b", "Y-%a%");
        var data = PLang.Tests.Shared.Make.Built(_app.actor.list.User.Context, "ref", "%a%");

        var result = await data.Value<global::app.type.item.text.@this>();

        await data.IsSuccess();
        await Assert.That(result?.ToString()).IsEqualTo("X-%b%");
    }

    // Chains of stored %var% references do NOT transitively resolve. Reading %a% returns
    // its stored bytes "%b%", not the leaf value at the end of the chain. The right way
    // to capture an indirection is at write time (`set %a% = %e%` resolves through the
    // chain when assigning), not at read time.
    [Test]
    public async Task AsT_DeepChain_NoTransitiveResolution()
    {
        await _app.actor.list.User.Context.Variable.Set("a", "%b%");
        await _app.actor.list.User.Context.Variable.Set("b", "%c%");
        await _app.actor.list.User.Context.Variable.Set("c", "%d%");
        await _app.actor.list.User.Context.Variable.Set("d", "%e%");
        await _app.actor.list.User.Context.Variable.Set("e", "leaf-value");
        var data = PLang.Tests.Shared.Make.Built(_app.actor.list.User.Context, "chain", "%a%");

        var result = await data.Value<global::app.type.item.text.@this>();

        await data.IsSuccess();
        await Assert.That(result?.ToString()).IsEqualTo("%b%");
    }

    // Reproduces the LlmFixer 280k-prompt explosion. A typed slot reading a stored container
    // (List<Dict>) used to walk the container's leaves a second time and re-resolve embedded
    // %var% strings against the current scope — turning literal %goal% / %x% / %y% inside
    // a Content payload into the builder's actual variable values. With the fix, the stored
    // container is returned verbatim: Content keeps its literal %var% bytes.
    //
    // Setup mirrors how the builder's `set %messages% = [{Content: "%goalForLlm%"}]` lands
    // in storage (variable.set's first walk substitutes %goalForLlm% into Content). The
    // bug fires on the second read at llm.query Messages=%messages%.
    [Test]
    public async Task AsT_TypedContainerSlot_StoredLeavesNotReResolved()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set("x", "BUILDER-X");
        await context.Variable.Set("y", "BUILDER-Y");

        // Mirrors what variable.set produces after walking [{Content: "%goalForLlm%"}]:
        // Content holds the rendered template's literal text, with embedded %var% as bytes.
        var stored = new List<object?>
        {
            new Dictionary<string, object?>(System.StringComparer.OrdinalIgnoreCase)
            {
                ["Role"] = "user",
                ["Content"] = "literal text with %x% and %y% inside"
            }
        };
        await context.Variable.Set(new global::app.data.@this<global::app.type.item.list.@this<global::app.type.item.@this>>("messages", new global::app.type.item.list.@this<global::app.type.item.@this>(System.Linq.Enumerable.Select(stored, d => _app.Data("", d)), _app.type.list[typeof(global::app.type.item.list.@this<global::app.type.item.@this>)]), context: context));

        var paramData = PLang.Tests.Shared.Make.Built(context, "Messages", "%messages%");
        var result = await paramData.Value<global::app.type.item.list.@this<global::app.type.item.dict.@this>>();

        await paramData.IsSuccess();
        var content = (string)result!.Clr<List<Dictionary<string, object?>>>()![0]["Content"]!;
        await Assert.That(content).IsEqualTo("literal text with %x% and %y% inside");
        // Negative assertion — the bug substituted these:
        await Assert.That(content).DoesNotContain("BUILDER-X");
        await Assert.That(content).DoesNotContain("BUILDER-Y");
    }

    // Closer LlmFixer reproducer: stored as Data<global::app.type.item.list.@this<object?>> (the actual minted type from
    // variable.set's MintTyped path), read as List<LlmMessage> (the actual llm.query slot).
    // The conversion goes List<object?> → List<LlmMessage> per element via JSON roundtrip —
    // which should preserve literal %var%, but the actual builder run shows substitution
    // happening somewhere in this exact path. Confirms whether the leak is in conversion.
    [Test]
    public async Task AsT_ListObjectSlot_AsListLlmMessage_StoredLeavesNotReResolved()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set("goal", new Dictionary<string, object?>(System.StringComparer.OrdinalIgnoreCase) { ["Name"] = "BuildGoal" });
        await context.Variable.Set("buildStart", 999_999_999L);

        // Mirrors what variable.set's MintTyped stores after walking the literal list.
        // Each element is a Dictionary<string, object?>, with Content carrying literal %var%.
        var stored = new List<object?>
        {
            new Dictionary<string, object?>(System.StringComparer.OrdinalIgnoreCase)
            {
                ["Role"] = "user",
                ["Content"] = "literal text with %goal.Name% and %buildStart% inside"
            }
        };
        await context.Variable.Set(new global::app.data.@this<global::app.type.item.list.@this<global::app.type.item.@this>>("fixerMessages", new global::app.type.item.list.@this<global::app.type.item.@this>(System.Linq.Enumerable.Select(stored, d => _app.Data("", d)), _app.type.list[typeof(global::app.type.item.list.@this<global::app.type.item.@this>)]), context: context));

        // Mirrors how llm.query reads %fixerMessages% — typed slot is List<LlmMessage>.
        var paramData = PLang.Tests.Shared.Make.Built(context, "Messages", "%fixerMessages%");
        var result = await paramData.Value<global::app.type.item.list.@this<global::app.module.llm.type.message.@this>>();

        await paramData.IsSuccess();
        var content = result!.Clr<List<global::app.module.llm.type.message.@this>>()![0].Content!;
        await Assert.That(content).IsEqualTo("literal text with %goal.Name% and %buildStart% inside");
        // Negative assertion — the bug substituted these:
        await Assert.That(content).DoesNotContain("BuildGoal");
        await Assert.That(content).DoesNotContain("999999999");
    }
}
