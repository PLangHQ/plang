# LLM Module

Query large language models with tool calling, structured output, conversation continuity, and caching. The default implementation is OpenAI-compatible and works with any API that follows the OpenAI chat completions format.

## Actions

### query

Send a query to an LLM.

```plang
- system: analyze sentiment
  user: %comment%
  schema: {sentiment: text, score: number}
  write to %result%
```

```plang
- system: you are a helpful assistant
  user: %question%
  write to %answer%
```

**Parameters:**

| Name | Type | Required | Default | Description |
|------|------|----------|---------|-------------|
| Message | list | yes | — | The messages, each a Role (system/user/assistant), Content and optional images |
| Tool | list | no | — | Goals available as tools for the LLM to call |
| OnToolCall | goal | no | — | Callback fired before/after each tool execution |
| OnValidateResponse | goal | no | — | Callback to validate the response. Return error to retry |
| OnStream | goal | no | — | For streamed chunks; see [Streaming](#streaming) |
| Schema | schema | no | — | The shape the answer must have: a schema file, fields with their types, or free words |
| Format | string | no | — | Response format: json, md, python, yaml, etc. |
| Model | string | no | gpt-6-luna | Model override |
| Conversation | conversation | no | — | The earlier answer whose conversation this query continues |
| Temperature | double | no | — | Sampling temperature (0.0 = most deterministic); left out, the model's own default |
| TopP | double | no | — | Nucleus sampling |
| Limit | limit | no | `{token: 16000, tool: 10, retry: 1}` | How far the query may go: tokens in the answer, tool calls, retries of an answer that doesn't fit its schema or fails validation. A member left out keeps its default |
| Cache | use / skip | no | use | Whether a kept answer is used and this one kept. Never for a query with tools |

A variable in a message is replaced by its value when the query is sent: `user: Say hello to %name%` sends `Say hello to Ingi` when `%name%` holds `Ingi`. A variable that does not exist fails the query, whole, instead of being sent as written. A `Message` parameter that is a variable holding nothing is refused with `ValueRequired` (400), naming the variable.

**Returns:** The LLM's response — parsed JSON object when format is json, extracted text for other formats, or raw text when no format is set.

## Schema and Format

### Schema

`schema` says what shape the answer has, in one of three ways. The format defaults to `json`.

| Written | Sent to the model | The answer |
|---|---|---|
| `schema: review.schema.json` | the file, whole, with its descriptions and comments | checked, and made that type |
| `schema: {sentiment: text, score: number}` | the fields as json schema | checked, and each field made its type |
| `schema: {sentiment: "one word, positive or negative"}` | the words as written | not checked |

An answer that doesn't fit is asked for again, the model told what is wrong, as often as `Limit.retry` allows; after that the step stops with `ValidationError` and nothing is set. `write to %review% as review.schema.json` means the same as `schema: review.schema.json`. A schema file is used only with the `json` format. What a schema is, and what goes to the model: [schema](../../Documentation/v0.2/schema.md#an-llm-step).

```plang
- system: extract entities
  user: %text%
  schema: {people: list of text, places: list of text}
  write to %entities%
- write out %entities.people[0]%
```

### Format

Format controls how the response is extracted. `json` is special (schema support + JSON validation). All other formats instruct the LLM to wrap the response in a code block, and the module extracts from it.

```plang
- system: convert this to python
  user: %csharpCode%
  format: python
  write to %pythonCode%
```

```plang
- system: explain this code
  user: %code%
  format: md
  write to %explanation%
```

| Format | Behavior |
|--------|----------|
| `json` | JSON validation + schema support. Extracts from code blocks on parse failure |
| `python`, `md`, `yaml`, etc. | Extracts content from matching code block in response |
| *(not set, no schema)* | Raw response returned as-is |

## Tools

Define goals as tools the LLM can call. Each tool has a name, description, typed parameters, and an optional `parallel` flag.

```plang
- system: you are a helpful assistant
  user: %question%
  tools:
    GetWeather, gets weather for a city, %city%(string), parallel
    SearchWeb, searches the web, %query%(string)
  onToolCall call DisplayToolStatus
  write to %answer%
```

The LLM decides which tools to call based on the descriptions. Tool results are sent back to the LLM automatically. The loop continues until the LLM responds with content (no more tool calls) or `limit.tool` is reached.

A query with tools is sent with the model's thinking off (`reasoning_effort: none`): a model or endpoint that doesn't take that field refuses the query.

### Parallel tool execution

When the LLM requests multiple tools in one response, they are called in order. A tool with `parallel` set runs on while the next is called; any other runs to its end first. The results go back in the order they were asked for.

### OnToolCall callback

Fires before and after each tool execution with `%name%`, `%arguments%`, `%status%` (starting/completed), and `%result%` (on completed). Its first `%!data%` holds them all (`%!data.name%`). A tool's goal likewise gets the model's arguments by name, and as `%!data%`.

```plang
DisplayToolStatus
- if %status% = 'starting'
  - write out 'Calling %name%...'
- if %status% = 'completed'
  - write out '%name% done'
```

## Validation

Use `OnValidateResponse` to validate the LLM's response. If the validation goal returns an error, the error message is sent back to the LLM for a retry, up to `limit.retry`. The goal finds the answer in `%response%`, and as its first `%!data%`.

```plang
- system: generate a haiku
  user: %topic%
  onValidateResponse call CheckHaiku
  write to %haiku%

CheckHaiku
- if %response% does not contain 3 lines
  - throw error 'Haiku must have exactly 3 lines'
```

## Streaming

The query refuses to stream: with `OnStream` set it answers `StreamNotSupported` (501) and the goal is never called. Leave `OnStream` out, and the whole answer comes at once.

## Conversation Continuity

Say which answer to continue, and the query carries that conversation's messages.

```plang
Start
- system: you are a helpful assistant
  user: What is PLang?
  write to %answer1%

- system: you are a helpful assistant
  user: Tell me more about that
  continue %answer1%
  write to %answer2%
```

The stored conversation includes the assistant's response. Format instructions are re-applied fresh on each call (they don't compound).

## Images

Send images in messages using file paths, URLs, or base64 strings.

```plang
- system: describe this image
  user: what do you see?
  images: https://example.com/photo.jpg
  write to %description%
```

Multiple images per message are supported. File paths are automatically read and base64-encoded.

## Caching

Responses are cached by default (persistent, hash-based). The cache key includes messages, model, temperature, top-p, the token limit, schema, and format, so a step that raises its token limit asks again. Caching is automatically skipped when tools are used. `%!llm.setting.cache%` set to `skip` (or `--module.llm.setting.cache=skip` on the command line) skips it for the whole run.

```plang
/ This will be cached
- system: translate to French
  user: Hello world
  write to %french%

/ Force a fresh call
- system: translate to French
  user: Hello world
  cache false
  write to %french2%
```

## Response Properties

The returned value carries metadata accessible via `%!` syntax:

| Property | Type | Description |
|----------|------|-------------|
| `RawResponse` | string | Raw text response from the LLM |
| `Model` | string | Model that was used |
| `Cached` | bool | Whether this came from cache |
| `PromptTokens` | int | Total prompt tokens across all API calls |
| `CompletionTokens` | int | Total completion tokens |
| `TotalTokens` | int | PromptTokens + CompletionTokens |
| `CachedTokens` | int | Prompt tokens the service billed as cached |
| `Cost` | decimal? | Estimated cost (null if the implementation has no pricing data) |
| `ToolCallCount` | int | Total tool calls executed |
| `ValidationRetries` | int | Number of validation retries |
| `Format` | string? | Effective format used |
| `Schema` | string? | Schema used |

```plang
- system: analyze this
  user: %text%
  schema: {sentiment: text}
  write to %result%
- write out 'Sentiment: %result.sentiment%'
- write out 'Tokens: %result!TotalTokens%, Cost: %result!Cost%'
```

## Configuration

The default OpenAI implementation reads the module's settings. A saved value wins; when none is saved, the key and the endpoint are the environment's.

| Setting | Default | Description |
|---------|---------|-------------|
| `%!llm.setting.endpoint%` | env `OPENAI_API_ENDPOINT`, else `https://api.openai.com/v1/chat/completions` | API endpoint |
| `%!llm.setting.key%` | env `OPENAI_API_KEY` | API authentication. Never shown |
| `%!llm.setting.model%` | `gpt-6-luna` | Model, when the step names none |

To use a different OpenAI-compatible API (e.g., Azure OpenAI, local models):

```plang
- set %!llm.setting.endpoint% = 'https://my-server.com/v1/chat/completions'
- set %!llm.setting.key% = %myKey%
```

### A query with no key

A query that finds no key asks once, secretly, and saves the answer on the asking actor's row, so it is not asked again. With no one to ask (no input, as in a script or a pipe), the query stops with `MissingLlmKey` (401): "This program uses an LLM and has no key, and no one gave one: set %!llm.setting.key% or the OPENAI_API_KEY environment variable."

### The builder's key

`plang build` asks the typesafe service which module and action each step means. That call has its own key, endpoint and model, apart from the module's:

| Setting | Default | Description |
|---------|---------|-------------|
| `%!llm.decider.setting.key%` | env `TYPESAFE_API_KEY` | The key a build is asked with. Never shown |
| `%!llm.decider.setting.endpoint%` | env `TYPESAFE_ENDPOINT`, else `https://api.typesafe.ai/v1/systemone` | Where the build's questions go |
| `%!llm.decider.setting.model%` | `jev-latest` | The model that answers them. `%!llm.setting.model%` does not change it |

A build that finds no key asks once, secretly (`Building needs a TypeSafe key for the decider. Paste it:`), and saves it on the asker's row. With no one to ask, the build stops with `MissingDeciderKey` (401), naming both ways to give one: "Building needs a TypeSafe key for the decider, and no one gave one: set %!app.module.llm.decider.setting.key% or the TYPESAFE_API_KEY environment variable." No request is sent without a key. A wrong key is the service's own error, not this one.

The implementation is swappable via the standard `code.setDefault` action (see [code module](code.md)).

## Secrets in a message

A model reads a message as a person does, so a [secret](../../doc/secrets.md) in it is always `****`: one the message names (`why does this fail? %key%`), one inside a value (`%form%`), one in a prompt built by a template file, and one in a tool's answer. The step does not stop. The key in the request's header is the real one.

A message's content can be any value, such as a dict or a list, and is made text when the message is made. An image or binary as content stops the step: images go in the message's `Images`.

## Examples

### Simple Query

```plang
Start
- system: you are a helpful assistant
  user: What is the capital of Iceland?
  write to %answer%
- write out %answer%
```

### Structured Output

```plang
Start
- system: extract product info
  user: %productDescription%
  schema: {name: text, price: number, category: text}
  write to %product%
- write out 'Product: %product.name% ($%product.price%)'
```

### Multi-Turn Conversation

```plang
Start
- system: you are a language tutor
  user: Teach me a word in Icelandic
  write to %lesson1%
- write out %lesson1%

- system: you are a language tutor
  user: Use it in a sentence
  continue %lesson1%
  write to %lesson2%
- write out %lesson2%
```

### Tool Calling

```plang
Start
- system: you are a weather assistant
  user: What's the weather in Reykjavik and London?
  tools:
    GetWeather, gets current weather for a city, %city%(string), parallel
  onToolCall call ShowToolProgress
  write to %answer%
- write out %answer%

GetWeather
- get 'https://api.weather.com/%city%', write to %weather%
- return %weather%

ShowToolProgress
- if %status% = 'starting'
  - write out 'Looking up %name%(%arguments%)...'
```
