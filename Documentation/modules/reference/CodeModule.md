# CodeModule

Hint: `[code]`  
Type: `PLang.Modules.CodeModule.Program`

Generate or Run existing c# code from user description. Only use if no other module is found or if [code] is defined.

## Methods

### RunFileCode

```
RunFileCode(PLang.Modules.CodeModule.Builder+FileCodeImplementationResponse implementation) : Object
```

Run a C# file you wrote, instead of having code generated. The first method of the first class runs. Variables in the step map to its parameters by name, the return value goes to the variable in 'write to'. The file is compiled at build into a .dll next to it; the .dll must be deployed with .build. A run makes no llm call.

- `implementation` *PLang.Modules.CodeModule.Builder+FileCodeImplementationResponse* — (see Type information in SupportingObjects)

Examples:

- run Ipv6.cs with %ip%, write to %full% => implementation="Ipv6.cs", ip="%ip%", write to %full%

### RunInlineCode

```
RunInlineCode(PLang.Services.CompilerService.CodeImplementationResponse implementation) : Object
```

- `implementation` *PLang.Services.CompilerService.CodeImplementationResponse* — (see Type information in SupportingObjects)

