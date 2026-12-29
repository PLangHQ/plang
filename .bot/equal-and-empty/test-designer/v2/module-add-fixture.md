# The `module.add` fixture, kept as text until it builds

No DLL built outside plang's test projects can hold an action: the generator writes `__action?.Variable(Context)` into every
handler (`PLang.Generators/Emission/Action/this.cs:271`), and `Variable` is internal (`goal/step/action/this.cs:478`), so the
build stops with CS1955. Both lines came with 420751fef. To be fixed after `option-read` is merged (it adds a second internal
call to the same generator). This fixture is the fix's red test.

## TestFixtures/ActionModule/ActionModule.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\PLang\PLang.csproj" />
    <!-- its action is a handler, so plang's generator runs over it, as over plang's own -->
    <ProjectReference Include="..\..\PLang.Generators\PLang.Generators.csproj" OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
  </ItemGroup>
</Project>
```

## TestFixtures/ActionModule/Greet.cs

```csharp
namespace app.module.greeting;

/// <summary>One action of one module, for the test that adds a module and removes it.</summary>
[global::app.module.Action("greet")]
public partial class Greet : global::app.module.IContext
{
    public global::System.Threading.Tasks.Task<global::app.data.@this<global::app.type.item.text.@this>> Start()
        => global::System.Threading.Tasks.Task.FromResult(
            Context.Ok<global::app.type.item.text.@this>("hello from an added module"));
}
```

## The test still to write

`test/…/module/module/`: add `ActionModule.dll` (beside the test), the module `greeting` is listed with `greet`; remove it,
and it's gone. A module the sub app added is its own, so this is also the only plang test of a remove that succeeds.
