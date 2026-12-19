namespace PLang.Tests.App.Surface;

/// <summary>
/// What a program may write: every member plang reads (<c>[LlmBuilder]</c>) on a plang value that has a public setter
/// that isn't init — the one door a navigation set goes through (<c>type.property.Write</c>). A shared object's own (a
/// goal's steps, a step's place) is never on it; a new public setter moves this list, and is reviewed.
/// </summary>
public class WritableTests
{
    // Kept writable on purpose: a frame's own place, which a program sets in a snapshot to say where its run goes on. The
    // rest are a run's own objects (an error, an llm message, a screen, a process), and the app's debugger, build and
    // testing, which a write makes, each with whether it is on (decisions 108–110). An identity is none of them: each of
    // its members is set at its birth only.
    private static readonly string[] Writable =
    [
        "app.call.action.this.index",
        "app.call.step.this.index",
        "app.error.this.Details",
        "app.error.this.Goal",
        "app.error.this.Params",
        "app.error.this.Step",
        "app.error.this.Variables",
        "app.error.this.call",
        "app.module.build.this.Enabled",
        "app.module.debug.this.Enabled",
        "app.module.llm.type.message.this.Content",
        "app.module.llm.type.message.this.Images",
        "app.module.llm.type.message.this.Role",
        "app.module.screen.type.screen.this.Verbose",
        "app.module.terminal.type.process.this.Id",
        "app.module.terminal.type.process.this.Program",
        "app.test.node.this.Enabled",
        "app.test.node.this.Path",
        "app.this.build",
        "app.this.debug",
        "app.this.test",
    ];

    [Test]
    public async Task WhatAProgramMayWrite_IsThePinnedList()
    {
        var item = typeof(global::app.type.item.@this);
        var found = item.Assembly.GetTypes()
            .Where(type => item.IsAssignableFrom(type))
            .SelectMany(type => type.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly)
                .Where(member => System.Reflection.CustomAttributeExtensions.GetCustomAttribute<global::app.LlmBuilderAttribute>(member) != null
                    && member.SetMethod is { IsPublic: true } setter
                    && !setter.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(System.Runtime.CompilerServices.IsExternalInit)))
                .Select(member => $"{type.FullName}.{member.Name}"))
            .Order(System.StringComparer.Ordinal)
            .ToArray();

        await Assert.That(string.Join("\n", found)).IsEqualTo(string.Join("\n", Writable));
    }
}
