using PLang.Tests.Shared;
using static PLang.Tests.App.Modules.db.Program;
using StepDef = PLang.Tests.Shared.Make.StepDef;

namespace PLang.Tests.App.Modules.db;

/// <summary>What a database gets of a value that is more than its characters: an encrypted one, one that came from outside,
/// one that lies in a file. A secret is in <see cref="DatabaseRunTests"/> and <see cref="ListAndFormTests"/>.</summary>
public class ValueInTests
{
    private const string Note = "insert into note(id, body) values (@id, @body)";
    private const string Content = "Anna Secretson";

    private static Task<Program> Notes() => With(Create("create table note(id integer primary key, body)"));

    private static Func<Program, StepDef> Into(string name, string module, string action, params (string, object?)[] property)
        => As($"{module} {action} into {name}", Do(module, action, property), Set(name, "%!data%"));

    private static Func<Program, StepDef> Read(string file) => Into("file", "file", "read", ("Path", file));

    // %order%, encrypted into %secret%
    private static async Task Encrypt(Program program)
        => await (await program.Run(Set("order", new Dictionary<string, object?> { ["buyer"] = Content }),
            Into("secret", "crypto", "encrypt", ("Value", "%order%")))).IsSuccess();

    // ---- encrypted

    // a column gives back characters, and decrypt opens none: the step stops, so nothing is saved that nobody can open
    [Test]
    [Arguments("itself")]
    [Arguments("in a dict")]
    [Arguments("in a dict in a dict")]
    [Arguments("in a list")]
    [Arguments("in a dict in a list")]
    [Arguments("a field of a form")]
    [Arguments("a field of a row")]
    public async Task WhatEncryptMade_StopsTheStep_AndNothingIsSaved(string where)
    {
        await using var program = await Notes();
        await Encrypt(program);
        var box = new Dictionary<string, object?> { ["body"] = "%secret%" };
        await (await program.Run(Set("box", box), Set("deep", new Dictionary<string, object?> { ["more"] = box }),
            Set("list", new List<object?> { "first", "%secret%" }), Set("rows", new List<object?> { box }))).IsSuccess();

        var stopped = await program.Run(where switch
        {
            "in a dict" => Insert(Note, ("body", "%box%")),
            "in a dict in a dict" => Insert(Note, ("body", "%deep%")),
            "in a list" => Insert(Note, ("body", "%list%")),
            "in a dict in a list" => Insert(Note, ("body", "%rows%")),
            "a field of a form" => Each("insert", null, Note, "%box%", "body"),
            "a field of a row" => Each("insert", null, Note, "%rows%", "body"),
            _ => Insert(Note, ("body", "%secret%")),
        });

        await Assert.That(stopped.Error?.Key).IsEqualTo("ValueRefused");
        await Assert.That(stopped.Error!.Message).Contains("@body").And.Contains("encrypted").And.Contains("Decrypt it");
        await Assert.That(program.Ask("select count(*) from note")).IsEqualTo("0");
    }

    [Test] public async Task WhatIsDecryptedAgain_IsSaved()
    {
        await using var program = await Notes();
        await Encrypt(program);

        await (await program.Run(Into("back", "crypto", "decrypt", ("Value", "%secret%")), Insert(Note, ("body", "%back.buyer%")))).IsSuccess();

        await Assert.That(program.Ask("select body from note")).IsEqualTo(Content);
    }

    // it came encrypted and opened where it was read: what is saved is open, as a save to .json is
    [Test] public async Task WhatCameEncrypted_IsSavedOpen()
    {
        await using var program = await Notes();
        await Encrypt(program);
        await (await program.Run(Do("file", "save", ("Path", "order.plang"), ("Value", "%secret%")), Read("order.plang"))).IsSuccess();
        await Assert.That(await System.IO.File.ReadAllTextAsync(program.At("order.plang"))).DoesNotContain(Content);

        await (await program.Run(Insert(Note, ("body", "%file.buyer%")), Insert(Note, ("body", "%file%")),
            Each("insert", null, Note, "%file%", "body=buyer"))).IsSuccess();

        await Assert.That(program.Ask("select body from note order by id")).IsEqualTo($"{Content},{{\"buyer\":\"{Content}\"}},{Content}");
    }

    // a value with no text of its own is never saved as the name of its class
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AValueWithNoTextOfItsOwn_StopsTheStep(bool isInAList)
    {
        await using var program = await Notes();
        await (await program.Run(Into("key", "key", "get"))).IsSuccess();

        var stopped = await program.Run(Insert(Note, ("body", isInAList ? new List<object?> { "%key%" } : "%key%")));

        await Assert.That(stopped.Error?.Key).IsEqualTo("ValueRefused").Because(program.Ask("select body from note"));
        await Assert.That(stopped.Error!.Message).Contains("key");
        await Assert.That(program.Ask("select count(*) from note")).IsEqualTo("0");
    }

    // ---- from outside

    // what a form says is saved as its characters: none of them is read as a variable of this program
    [Test]
    [Arguments("%user.id%")]
    [Arguments("hello %user.id% there")]
    [Arguments("%form.name%")]
    public async Task CharactersOfAVariable_FromOutside_AreSavedAsTheyAre(string written)
    {
        await using var program = await Notes();
        await System.IO.File.WriteAllTextAsync(program.At("form.json"),
            System.Text.Json.JsonSerializer.Serialize(new { name = written, tag = new[] { written }, more = new { name = written } }));
        await (await program.Run(Is(7L), Into("form", "file", "read", ("Path", "form.json")))).IsSuccess();

        await (await program.Run(Each("insert", null, Note, "%form%", "body=name"), Insert(Note, ("body", "%form.name%")),
            Insert(Note, ("body", "%form.tag%")), Insert(Note, ("body", "%form.more%")))).IsSuccess();

        await Assert.That(program.Ask("select body from note order by id"))
            .IsEqualTo($"{written},{written},[\"{written}\"],{{\"name\":\"{written}\"}}");
    }

    // a value that says it is a variable, in what somebody else sent, is refused, and nothing of ours is saved
    [Test] public async Task AVariableFromOutside_IsNeverOurs()
    {
        await using var program = await Notes();
        await (await program.Run(Is("ours-made-up"))).IsSuccess();
        // as a message leaves it: bytes nobody has read
        await program.User.Variable.Set("form", new global::app.data.@this("form", new global::app.type.item.wire.@this(
            """{"name":{"type":{"name":"variable"},"value":"%user.id%"}}""", program.App.type.list["dict"], program.App.type.list.Plang,
            global::app.View.Out), context: program.User));

        var stopped = await program.Run(Each("insert", null, Note, "%form%", "body=name"));

        await Assert.That(stopped.Error?.Key).IsEqualTo("CreateItemDeclined").Because(program.Ask("select body from note"));
        await Assert.That(program.Ask("select count(*) from note")).IsEqualTo("0");
    }

    // ---- a file

    [Test]
    [Arguments("note.txt", "hello from the file")]
    [Arguments("note.txt", "%user.id%")]
    [Arguments("note.json", "{\"total\":42}")]
    public async Task AFile_IsSavedAsItsContent(string file, string content)
    {
        await using var program = await Notes();
        await System.IO.File.WriteAllTextAsync(program.At(file), content);
        await (await program.Run(Is(7L), Read(file))).IsSuccess();

        await (await program.Run(Insert(Note, ("body", "%file%")))).IsSuccess();

        await Assert.That(program.Ask("select typeof(body), body from note")).IsEqualTo($"text {content}");
    }

    // with a type (an image) or without one
    [Test]
    [Arguments("logo.png")]
    [Arguments("logo.bin")]
    public async Task AFileOfBytes_IsSavedAsItsBytes(string file)
    {
        await using var program = await Notes();
        await System.IO.File.WriteAllBytesAsync(program.At(file), [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0xFF]);
        await (await program.Run(Read(file))).IsSuccess();

        await (await program.Run(Insert(Note, ("body", "%file%")))).IsSuccess();

        await Assert.That(program.Ask("select typeof(body), hex(body) from note")).IsEqualTo("blob 89504E470D0A1A0A00FF");
    }

    // inside a dict it is its content too, never where it lies
    [Test]
    [Arguments("note.txt", "hello", "\"hello\"")]
    [Arguments("note.json", "{\"total\":42}", "{\"total\":42}")]
    public async Task AFileInADict_IsItsContentThere(string file, string content, string kept)
    {
        await using var program = await Notes();
        await System.IO.File.WriteAllTextAsync(program.At(file), content);
        await (await program.Run(Read(file), Set("box", new Dictionary<string, object?> { ["it"] = "%file%" }))).IsSuccess();

        await (await program.Run(Insert(Note, ("body", "%box%")), Insert(Note, ("body", new List<object?> { "%file%" })))).IsSuccess();

        await Assert.That(program.Ask("select body from note order by id")).IsEqualTo($"{{\"it\":{kept}}},[{kept}]");
    }
}
