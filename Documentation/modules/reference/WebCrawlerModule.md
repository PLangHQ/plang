# WebCrawlerModule

Hint: `[webcrawler]`  
Type: `PLang.Modules.WebCrawlerModule.Program`

Run a browser instance, browse a website, input values and click on html elements, sendkeys, wait for browser and extract content. Never for `redirect to ...`: a redirect sends the visitor of a web request elsewhere, which is the webserver's job

## Methods

### AcceptAlert

```
AcceptAlert() : String
```


### AddDefaultRequestHeader

```
AddDefaultRequestHeader(Dictionary<String, Object> headers = null) : object
```


### AssertPageContains

```
AssertPageContains(PLang.Modules.WebCrawlerModule.Program+AssertCheck assertCheck) : object
```

- `assertCheck` *PLang.Modules.WebCrawlerModule.Program+AssertCheck* — (see Type information in SupportingObjects)

### Click

```
Click(String cssSelector, Int32 elementAtToClick = 0, Boolean clickAllMatchingElements = False, Nullable<Int32> timeoutInSeconds = null, Int32 waitAfterInMilliseconds = 0) : object
```

waitAfterInMilliseconds pauses after the click, for a page that repaints a moment later, e.g. 'click #next, wait 2 seconds' => waitAfterInMilliseconds: 2000


### ClickOnElement

```
ClickOnElement(PLang.Modules.WebCrawlerModule.PlangWebElement element) : object
```

- `element` *PLang.Modules.WebCrawlerModule.PlangWebElement* — (see Type information in SupportingObjects)

### CloseBrowser

```
CloseBrowser() : object
```


### EvaluateJavascript

```
EvaluateJavascript(String script, Int32 waitAfterInMilliseconds = 0) : Object
```

Runs javascript inside the open page, in the browser, and returns what the script returns. e.g. 'run javascript "document.title" in the browser, write to %title%'. Not the same as [ui] execute javascript, which sends script to the user's browser through the webserver.


### ExtractClassesToList

```
ExtractClassesToList(String[] cssSelectors, String fromCssSelector) : Object
```


### ExtractContent

```
ExtractContent(String cssSelector = null, PLang.Modules.WebCrawlerModule.PlangWebElement element = null, String outputFormat = html) : String
```

When cssSelector is null, all html is retrieved from page. outputFormat=html|md

- `cssSelector` *String*, default `null`
- `element` *PLang.Modules.WebCrawlerModule.PlangWebElement*, default `null` — (see Type information in SupportingObjects)
- `outputFormat` *String*, default `html`

### FindElementAndExtractAttribute

```
FindElementAndExtractAttribute(String attribute, String cssSelector = null, PLang.Modules.WebCrawlerModule.PlangWebElement element = null) : String
```

- `attribute` *String*
- `cssSelector` *String*, default `null`
- `element` *PLang.Modules.WebCrawlerModule.PlangWebElement*, default `null` — (see Type information in SupportingObjects)

### GetBrowserInstance

```
GetBrowserInstance(String browserType = Chrome, Boolean headless = False, String profileName = , Boolean kioskMode = False, Dictionary<String, Object> argumentOptions = null, Nullable<Int32> timoutInSeconds = null, Boolean hideTestingMode = False, PLang.Models.GoalToCallInfo onRequest = null, PLang.Models.GoalToCallInfo onResponse = null, Int32 closeAfterIdleMinutes = 10, String browserPath = null) : PLang.Modules.WebCrawlerModule.Models.BrowserInstance
```

- `browserType` *String*, default `Chrome`
- `headless` *Boolean*, default `False`
- `profileName` *String*, default ``
- `kioskMode` *Boolean*, default `False`
- `argumentOptions` *Dictionary<String, Object>*, default `null`
- `timoutInSeconds` *Nullable<Int32>*, default `null`
- `hideTestingMode` *Boolean*, default `False`
- `onRequest` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onResponse` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `closeAfterIdleMinutes` *Int32*, default `10`
- `browserPath` *String*, default `null`

### GetElement

```
GetElement(String cssSelector = null, Object parentElement = null, String position = null) : PLang.Modules.WebCrawlerModule.PlangWebElement
```

Gets one element from the dom by cssSelector, when cssSelector is null it uses that last element accessed. parentElement is either cssSelector or an PlangWebElement being references. position=null|first|last|idx|%variable%, idx is a number


### GetElementByText

```
GetElementByText(String text, String operatorOnText = equals, Nullable<Int32> timeoutInSeconds = null, String cssSelector = null) : PLang.Modules.WebCrawlerModule.PlangWebElement
```

operatorOnText can be equals|contains|startswith|endswith


### GetElements

```
GetElements(String cssSelector = null, Object parentElement = null) : List<PlangWebElement>
```

Get elements from page by cssSelector, when cssSelector is null it uses that last element accessed. parentElement is either cssSelector or an PlangWebElement being references


### GetElements

```
GetElements(String cssSelector = null, String shadowDomCssSelector = null) : PLang.Modules.WebCrawlerModule.PlangWebElement
```


### GetElementsInsideElement

```
GetElementsInsideElement(String elementName, Microsoft.Playwright.IElementHandle element = null) : List<PlangWebElement>
```


### GetPage

```
GetPage(Int32 idx = -1) : Microsoft.Playwright.IPage
```


### GetRequestHeaders

```
GetRequestHeaders(List<String> keys = null, String keyOperator = equals, String value = null, String valueOperator = contains) : Object
```

keys of the header, find by value where operation (startwith|endwith|equals|contains), request object can be null, will use the pages request


### GetResponseHeaders

```
GetResponseHeaders(List<String> keys = null, String keyOperator = equals, String value = null, String valueOperator = contains) : Object
```

key of the header, find by value where operation (startwith|endwith|equals|contains), request object can be null, will use the pages request


### GetUriFromPage

```
GetUriFromPage(Nullable<Int32> tabIndex = null) : Uri
```


### Input

```
Input(String value, String cssSelector = null, Nullable<Int32> timeoutInSeconds = null) : object
```

set the value of an input by cssSelector


### NavigateToUrl

```
NavigateToUrl(String url, String browserType = Chrome, Boolean headless = False, String profileName = , Boolean kioskMode = False, Dictionary<String, Object> argumentOptions = null, Nullable<Int32> timeoutInSeconds = null, Boolean hideTestingMode = False, Int32 pageIndex = -1, Int32 waitAfterInMilliseconds = 0, Int32 closeAfterIdleMinutes = 10, PLang.Models.GoalToCallInfo onRequest = null, PLang.Models.GoalToCallInfo onResponse = null, PLang.Models.GoalToCallInfo onWebsocketReceived = null, PLang.Models.GoalToCallInfo onWebsocketSent = null, PLang.Models.GoalToCallInfo onConsoleOutput = null, PLang.Models.GoalToCallInfo onWorker = null, PLang.Models.GoalToCallInfo onDialog = null, PLang.Models.GoalToCallInfo onLoad = null, PLang.Models.GoalToCallInfo onDOMLoad = null, PLang.Models.GoalToCallInfo onFileChooser = null, PLang.Models.GoalToCallInfo onIFrameLoad = null, PLang.Models.GoalToCallInfo onDownload = null, String browserPath = null, PLang.Models.GoalToCallInfo onClose = null) : object
```

opens a page to a url in a browser this app runs. Never for `redirect to ...` (the webserver redirects the visitor). browserType=Chrome|Edge|Firefox|IE|Safari. hideTestingMode tries to disguise that it is a bot: the page does not see that a program drives the browser (navigator.webdriver is false). waitAfterInMilliseconds pauses after the page has loaded, for a page whose client script paints the content a moment later, e.g. 'navigate to x, wait 3 seconds' => waitAfterInMilliseconds: 3000. The browser stays open across goals until 'close browser' or until it has been unused for closeAfterIdleMinutes. closeAfterIdleMinutes=0 means never close it for being idle, e.g. 'never close the browser' or 'keep the browser open' => closeAfterIdleMinutes: 0. browserPath is the browser program to run instead of the Chromium plang downloads, e.g. the one the operating system installs: 'use browser //usr/bin/chromium' => browserPath: "//usr/bin/chromium". Leave it empty when the step names no browser program. argumentOptions are the browser's command line switches, one entry per switch, the switch name as key and its value as value, empty for a switch without a value: 'arguments --disable-gpu, --lang=is' => argumentOptions: {"--disable-gpu": "", "--lang": "is"}. The browser runs in its sandbox unless the app runs as root; 'without sandbox' => argumentOptions: {"--no-sandbox": ""}

- `url` *String*
- `browserType` *String*, default `Chrome`
- `headless` *Boolean*, default `False`
- `profileName` *String*, default ``
- `kioskMode` *Boolean*, default `False`
- `argumentOptions` *Dictionary<String, Object>*, default `null`
- `timeoutInSeconds` *Nullable<Int32>*, default `null`
- `hideTestingMode` *Boolean*, default `False`
- `pageIndex` *Int32*, default `-1`
- `waitAfterInMilliseconds` *Int32*, default `0`
- `closeAfterIdleMinutes` *Int32*, default `10`
- `onRequest` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onResponse` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onWebsocketReceived` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onWebsocketSent` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onConsoleOutput` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onWorker` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onDialog` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onLoad` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onDOMLoad` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onFileChooser` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onIFrameLoad` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onDownload` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `browserPath` *String*, default `null`
- `onClose` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)

### ReloadPage

```
ReloadPage(Microsoft.Playwright.PageReloadOptions options = null) : object
```

- `options` *Microsoft.Playwright.PageReloadOptions*, default `null` — (see Type information in SupportingObjects)

### RemoveHeaderFromRequest

```
RemoveHeaderFromRequest(String url, List<String> headersToRemove = null) : object
```

url can be regex. when user does not define url match all with url=**/*


### SaveDownload

```
SaveDownload(Object download, String path) : String
```

Save a file the browser downloaded, in the goal of `on download call X`, e.g. `save download %!download% to "downloads/%!download.SuggestedFilename%"`. It waits until the download has finished and returns the path. A download that is not saved is deleted when the browser closes


Examples:

- save download %!download% to "downloads/%!download.SuggestedFilename%", write to %file% => download="%!download%", path="downloads/%!download.SuggestedFilename%", ReturnValues = %file%

### ScrollToBottom

```
ScrollToBottom() : object
```


### ScrollToElement

```
ScrollToElement(PLang.Modules.WebCrawlerModule.PlangWebElement element) : object
```

- `element` *PLang.Modules.WebCrawlerModule.PlangWebElement* — (see Type information in SupportingObjects)

### ScrollToElementByCssSelector

```
ScrollToElementByCssSelector(String cssSelector) : object
```


### SelectByText

```
SelectByText(String text, String cssSelector = null, Nullable<Int32> timeoutInSeconds = null) : object
```

select an option by its text in select input by cssSelector


### SelectByValue

```
SelectByValue(String value, String cssSelector = null, Nullable<Int32> timeoutInSeconds = null) : object
```

select an option by its value in select input by cssSelector


### SendKey

```
SendKey(String value, String cssSelector = null, Nullable<Int32> timeoutInSeconds = null, Boolean humanStyle = False) : object
```

Writes a text to an element


### SetFocus

```
SetFocus(String cssSelector = null, Nullable<Int32> timoutInSeconds = null) : object
```


### SetTextOnElement

```
SetTextOnElement(String text, String cssSelector = null, Nullable<Int32> timeoutInSeconds = null, Boolean clearElementFirst = False) : object
```

set the text of an element other than input by cssSelector


### StartBrowser

```
StartBrowser(String browserType = Chrome, Boolean headless = False, String profileName = , Boolean kioskMode = False, Dictionary<String, Object> argumentOptions = null, Nullable<Int32> timoutInSeconds = null, Boolean hideTestingMode = False, PLang.Models.GoalToCallInfo onRequest = null, PLang.Models.GoalToCallInfo onResponse = null, Int32 closeAfterIdleMinutes = 10, String browserPath = null, PLang.Models.GoalToCallInfo onClose = null, PLang.Models.GoalToCallInfo onDownload = null) : PLang.Modules.WebCrawlerModule.Models.BrowserInstance
```

browserType=Chrome|Edge|Firefox|Safari. hideTestingMode tries to disguise that it is a bot: the page does not see that a program drives the browser (navigator.webdriver is false). when user want to use the default profile, set profileName="default". profileName written as a folder path, e.g. "/.db/browser", is the folder the browser profile lives in: it is created if missing and everything the page stores, cookies, localStorage and IndexedDB, is still there on the next call and after a restart. Without it the browser starts empty each time, so anything the site remembers about the visitor, a signed in session included, is gone. browserPath is the browser program to run instead of the Chromium plang downloads, e.g. the one the operating system installs: 'use browser //usr/bin/chromium' => browserPath: "//usr/bin/chromium". Leave it empty when the step names no browser program. argumentOptions are the browser's command line switches, one entry per switch, the switch name as key and its value as value, empty for a switch without a value: 'arguments --disable-gpu, --lang=is' => argumentOptions: {"--disable-gpu": "", "--lang": "is"}. The browser runs in its sandbox unless the app runs as root; 'without sandbox' => argumentOptions: {"--no-sandbox": ""}

- `browserType` *String*, default `Chrome`
- `headless` *Boolean*, default `False`
- `profileName` *String*, default ``
- `kioskMode` *Boolean*, default `False`
- `argumentOptions` *Dictionary<String, Object>*, default `null`
- `timoutInSeconds` *Nullable<Int32>*, default `null`
- `hideTestingMode` *Boolean*, default `False`
- `onRequest` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onResponse` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `closeAfterIdleMinutes` *Int32*, default `10`
- `browserPath` *String*, default `null`
- `onClose` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onDownload` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)

### Submit

```
Submit(String cssSelector = null, Nullable<Int32> timeoutInSeconds = null) : object
```


### SwitchTab

```
SwitchTab(Int32 tabIndex) : object
```


### TakeScreenshotOfWebsite

```
TakeScreenshotOfWebsite(String saveToPath, Boolean overwrite = False, String cssSelector = null) : object
```


### UploadFile

```
UploadFile(List<String> paths = null, String cssSelector, Nullable<Int32> timeoutInSeconds = null) : object
```

Puts one or more files into a file input (input[type=file]) by cssSelector, e.g. `upload file "/files/invoice.pdf" to "#attachment"` => paths ["/files/invoice.pdf"], cssSelector "#attachment". Several files only when the input allows multiple


### Wait

```
Wait(Int32 milliseconds = 1000) : object
```


### WaitForElementToAppear

```
WaitForElementToAppear(String cssSelector, Int32 timeoutInSeconds = 30, Boolean waitForElementToChange = False) : object
```


### WaitForUrl

```
WaitForUrl(String expectedUrl, Int32 timeoutInSeconds) : object
```


