namespace PLang.Tests.App.Types;

// plang-types — Stage 1
// The catalog the LLM reads emits, per type, its properties annotated with their types,
// so member access type-checks (`image(path) => …, Path(path)`; `path.Exists`).
// Kind vocabulary appears only for developer-meaningful kinds (number's int/decimal/double/long).
//
// Stage 1 lands the catalog mechanism (Entry.Kinds + Properties rendering). The
// image / number-specific assertions in this file are exercised against synthetic
// fixture types so the wiring is verified without waiting for Stage 3/5.

public class TypedPropertyCatalogTests
{
    // Fixtures are values (items): only a value is a plang type the catalog lists.
    [global::app.Attributes.PlangType("kind-fixture-image")]
    public sealed class FixtureImage : global::app.type.item.@this
    {
        public static string Shape => "string";
        public static string? Build(object? value) => "jpg";
        [global::app.LlmBuilder]
        public global::app.type.item.path.@this? Path { get; init; }
    }

    [global::app.Attributes.PlangType("kind-fixture-number")]
    public sealed class FixtureNumber : global::app.type.item.@this
    {
        public static string Shape => "string";
        public static System.Collections.Generic.IReadOnlyList<string> Kinds { get; }
            = new[] { "int", "decimal", "double", "long" };
    }

    [global::app.Attributes.PlangType("kind-fixture-bare")]
    public sealed class FixtureBare : global::app.type.item.@this
    {
        public static string Shape => "string";
    }

    private global::app.type.list.@this _types = null!;

    [Before(Test)]
    public void Setup()
    {
        _types = global::PLang.Tests.Root.Code(global::app.Wiring.none).type;
        // the fixtures' assembly comes in as code.load brings one in
        _types.Add(typeof(TypedPropertyCatalogTests).Assembly, global::PLang.Tests.Parent.Actor.Context);
    }

    private global::app.type.@this? FindEntry(string name)
        => _types.Contains(name) ? _types[name] : null;

    [Test]
    public async Task Catalog_ImageEntry_ListsPathPropertyWithItsType()
    {
        var image = FindEntry("kind-fixture-image");
        await Assert.That(image).IsNotNull();
        await Assert.That(image!.Property).IsNotNull();
        var pathProp = image.Property!.FirstOrDefault(p => p.Name == "path");
        await Assert.That(pathProp).IsNotNull();
        await Assert.That(pathProp!.Type.ToString()).IsEqualTo("path");
    }

    [Test]
    public async Task Catalog_PathEntry_ListsContextMethodAsField_InDeclarationOrder()
    {
        // Mime needs the asker's context, so it is a one-context method — the catalog
        // still lists it as the same field, where it is declared among the properties.
        var path = FindEntry("path");
        await Assert.That(path).IsNotNull();
        var names = path!.Property!.Select(p => p.Name + ":" + p.Type.ToString()).ToList();
        var at = names.IndexOf("name:text");
        await Assert.That(at).IsGreaterThanOrEqualTo(0).Because(string.Join(", ", names));
        await Assert.That(string.Join(", ", names.Skip(at).Take(4))).IsEqualTo(
            "name:text, stem:text, mime:text, parent:path");
    }

    [Test]
    public async Task Catalog_TypeProperties_RenderTypeAnnotation_PerProperty()
    {
        // A type surfaces each [LlmBuilder]-marked property with its
        // PLang type name (the typed-property annotation that lets LLM-driven
        // dot navigation type-check).
        var image = FindEntry("kind-fixture-image");
        await Assert.That(image).IsNotNull();
        await Assert.That(image!.Property!.Any(p => p.Type.ToString() == "path")).IsTrue();
    }

    [Test]
    public async Task Catalog_HighLevelTypeAppearsAlone_WhenNoKind()
    {
        // A bare scalar type (no Kinds, no properties) appears in the catalog
        // with just its shape — no kind suffix, no property list.
        var bare = FindEntry("kind-fixture-bare");
        await Assert.That(bare).IsNotNull();
        await Assert.That(bare!.Property).IsNull();
    }
}
