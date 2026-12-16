# WindowAppModule

Hint: `[windowapp]`  
Type: `PLang.Modules.WindowAppModule.Program`

## Methods

### RunWindowApp

```
RunWindowApp(PLang.Models.GoalToCallInfo goalName, Int32 width = 800, Int32 height = 450, String iconPath = null, String windowTitle = plang) : object
```

goalName is required. It is one word. Example: call !NameOfGoal, run !Google.Search. Do not use the names in your response unless defined by user. The window is drawn by whoever started the app (the desktop, a browser); the goal runs and the app is kept running until `end app`, so the app needs no `start listening on stdio` to stay open

- `goalName` *PLang.Models.GoalToCallInfo* — (see Type information in SupportingObjects)
- `width` *Int32*, default `800`
- `height` *Int32*, default `450`
- `iconPath` *String*, default `null`
- `windowTitle` *String*, default `plang`

