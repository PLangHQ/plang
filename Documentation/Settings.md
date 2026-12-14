# Plang Settings Documentation

## Introduction

In Plang, settings are a powerful feature that allows you to manage configuration values dynamically. This document will guide you through retrieving, adding, and customizing settings in Plang. Whether you're a beginner or an advanced user, this guide will help you understand how to effectively use settings in your Plang applications.

## The goal for setting

The goal of Plang is to avoid the nightmare of complex configuration setups. Instead of getting lost in layers of settings, plang tries to streamline the process. For example, if your Plang app detects a missing setting, it can notify the admin, wait for input, and automatically apply the update—keeping things simple and running smoothly without endless configuration headaches.

## Retrieving Settings

To retrieve a setting in Plang, you can use the syntax `%Settings.Name_of_Key%`. For example, to access an API key stored in settings, you would use `%Settings.API_KEY%`. If the setting is not found or is empty, Plang will prompt the user to provide the value.

### Example

```plang
APIRequest
- get http://some-api.com
    Bearer: %Settings.Some_API_Key%
```

In this example, Plang will attempt to retrieve the `Some_API_Key` from the settings. If the key is not found, the user will be prompted to enter it.

## Adding New Settings Keys

When you reference a setting like `%Settings.MyKey%` in your Plang code, Plang will search for this key in the settings database located at `.db/system.sqlite`. If the key exists, its value will be returned. If not, Plang will ask the user for the value using the `AskUserHandler`, which can be customized.

To change or remove a key, you will need to open the `.db/system.sqlite` database with a database tool.

## A missing setting when no one is there

The question is asked only when someone can answer it.

- **In a web request, a scheduled job or a goal called with `dont wait`** a missing setting is an error, `MissingSetting` (500):
  "The setting X has no value". The step stops, and the error goes to the app's error handler like any other. Nothing
  is asked and nothing is stored.
- **In a goal run for a call from outside** (iroh, a named pipe, stdio) it is the same error, and the caller gets it back
  when nothing handles it (since 0.1.19.203).
- **At the command line with stdin closed** (a script, `< /dev/null`), or when the answer is empty, it is the same error,
  `MissingSetting`. Nothing is stored. A row stored empty counts as missing.
- **Setting it to nothing** (`set %Settings.X% = %empty%`, or `write to %Settings.X%` from a call that gave null) is the
  same error, `MissingSetting`, and the stored value stays as it was.
- **A step that fails** and gives no value writes nothing to `%Settings.X%` (since 0.1.19.189): `on error` gets the step's
  own error, e.g. a peer's refusal in `tell ... write to %Settings.X%`. Other variables:
  [What `write to` gets when a step fails](./ErrorHandler.md#what-write-to-gets-when-a-step-fails).

Since 0.1.19.271 this includes the step that reads the setting itself: its `on error` and the step error events get
the error. An `on error` without a key on such a step catches it too.

An error handler can get the value from somewhere else (a vault, a file) and run the step again:

```plang
- get https://api.example.com/servers, headers {"Authorization": "Bearer %Settings.ApiToken%"}, write to %servers%
    on error key: MissingSetting, call LoadToken, retry

LoadToken
- ...get the token, write to %token%
- set %Settings.ApiToken% = %token%
```

The error names the setting in `%!error.Properties.SettingName%` (`ApiToken`, without the environment), so one handler can
fetch any key by its name. The question asked at a terminal starts with the name too: `ApiToken: ...`.

The same works while building. A missing llm key (`OpenAiKey`) or decider key (`TypeSafeApiKey`) fails the step being
built with `MissingSetting`, and the app's builder event (`events/BuilderEvents.goal`) can set it and build the step again:

```plang
BuilderEvents
- on step error, key: "MissingSetting", call /events/Builder/SetKey

SetKey
- set %name% = %!error.Properties.SettingName%
- read file "/.secrets/%name%.txt", write to %key%
- if %name% is "OpenAiKey" then
    - set %Settings.OpenAiKey% = %key%
- if %name% is "TypeSafeApiKey" then
    - set %Settings.TypeSafeApiKey% = %key%
- retry
```

A setting that may be absent gets a default in the step. Then nothing is asked and nothing is stored, wherever it runs:

```plang
- set %pageSize% = %Settings.PageSize%, default is "20"
```

Otherwise never rely on a setting being absent:

- A test instance sets a dummy for **every** `%Settings.X%` the app reads ([Mocking a provider](./TalkingToAnApi.md#mocking-a-provider-for-a-test-instance)).
- A deploy check compares the `%Settings.X%` names used in the goals with `select Key from Settings` and fails by name for any
  that is missing ([Deploying a new version](./Deploy.md)).

## A secret stays in `%Settings.X%`

Write `%Settings.X%` in the step that uses it. Never copy it into a variable first:

```plang
- get https://api.example.com/servers, headers {"Authorization": "Bearer %Settings.ApiToken%"}, write to %servers%
```

When that step fails, the error shows the step as written, `Bearer %Settings.ApiToken%`, and never the value.

A setting's value is **sensitive**: wherever it is copied to (`set %token% = %Settings.ApiToken%`, `"Bearer %token%"`), it is
hidden as `****` and the last 4 characters (`****` when shorter than 12) in an error (`%!error%`, "Variables in step"), the log
and a request to the llm. Modules get the real value. Mark any other value the same way with `as sensitive`:

```plang
- set %password% = %request.password% as sensitive
```

What the app writes out is its own output and gets the real value: `write out` (console and web response), render, files,
http requests, a process and an iroh peer. Only errors, the log and llm requests hide it. Values shorter than 6 characters
are not hidden.

The name of a setting can have a variable in it, to pick one of several keys without the key going into a variable:

```plang
- set %project% = "Finland"
- get https://api.example.com/servers, headers {"Authorization": "Bearer %Settings.Token%project%%"}, write to %servers%
```

`%Settings.Token%project%%` reads `Settings.TokenFinland`. The variable's value may only hold letters, digits and `_`;
anything else is an error.

Writing composes the name the same way, since 0.1.19.220: `set %Settings.%name%% = %value%` and
`set machine setting %Settings.%name%% = %value%` save the setting named by %name%. Before it, a setting literally
called `name` was saved.

## The environment is part of the key

`set environment "production"` makes `%Settings.X%` read the row `production.X`; `dev` reads `dev.X`. `production` is the default.
A copy of the production `system.sqlite` has `production.` rows only, so a test instance that runs as `dev` finds none of them. Run a
test instance with the same environment as production.

## The llm key is `%Settings.OpenAiKey%`

The key the build and `[llm]` steps use with `--llmservice=openai` is `%Settings.OpenAiKey%` (`InceptionKey`, `PoolsideKey` for
those services). `set %Settings.OpenAiKey% = ...` changes the key the llm service uses, and an answer to the question is stored
there. A key stored by an older runtime is in a row of the service's own (`PLang.Services.OpenAi.OpenAiService`); it is used
only while `%Settings.OpenAiKey%` has no value.

The builder's decider key is `%Settings.TypeSafeApiKey%` in the same way (an older runtime stored it in a row of
`PLang.Services.Typesafe.TypesafeDecider`, read while the setting has no value). `plang build --decider=off` builds
without it.

## A setting for the whole machine

A key that every app on a machine uses is saved once, for the machine (since 0.1.19.186):

```plang
- set machine setting %Settings.OpenAiKey% = %key%
```

Check `.build/<Goal>/NN. *.pr`: `Function.Name` is `SetMachineSettingValue` (and not `SetSettingValue`).

`%Settings.OpenAiKey%` then reads the app's own setting first, and the machine's when the app gives it no value. Only when
neither has one is it a missing setting. This holds for every `%Settings.X%`, the llm key and the decider key included. It is
kept per environment like the app's own settings. `set %Settings.X% = ...` still saves for the app alone.

The machine's settings are one database, `<shared folder>/machine/.db/system.sqlite`, apart from the llm cache. On Linux and
macOS only the user who owns it can read it (file 600, folders 700), so "the machine" means the apps that run as that user
(or as root). The shared folder is `/var/lib/plang` when it exists and is writable, else `~/.local/share/plang`; the
environment variable `sharedpath` points it elsewhere. On Windows the folder's access rules apply, and
`C:\ProgramData\plang` can be read by the other users of the machine.

One builder event can fetch a missing key for the first app on a machine, and every later app finds it there:

```plang
SetKey
- set %name% = %!error.Properties.SettingName%
- read file "/.secrets/%name%.txt", write to %key%
- if %name% is "OpenAiKey" then
    - set machine setting %Settings.OpenAiKey% = %key%
- if %name% is "TypeSafeApiKey" then
    - set machine setting %Settings.TypeSafeApiKey% = %key%
- retry
```

## The setup ledger lives here too

The list of setup steps that have already run is a row in the same file (`production.SetupRunOnce`, per environment). A copy of
`system.sqlite` carries it, so a test copy does not repeat setup that production already ran. See [Setup and migrations](./SetupAndMigrations.md).

## Advanced Customization

For advanced users, Plang allows customization of the settings service. This is useful if you want to use a custom storage medium for settings, such as environment files, cloud secret managers, or other secure storage solutions.

### Overwriting the Settings Service

You can overwrite the default settings service by injecting your own implementation. This is done by implementing the `ISettingsRepository` interface and injecting the DLL.

```plang
Start
- inject settings, 'mysettings', global
```

This command tells the Plang runtime to inject the service located in the `services/mysettings/*.dll` folder and sets it to be global to the application.

### Customizing how it asks user

If you want to customize how Plang asks the user for input, you can inject your own [`AskUserHandler` service](https://github.com/PLangHQ/plang/blob/main/Documentation/Services.md#askuser-service). This is useful if you want to handle user prompts differently.

Let’s say you have a Plang app running on a server. You can configure it to alert your admin if a setting is missing. The app could [send a message](https://github.com/PLangHQ/plang/blob/main/Documentation/blogs/Messaging.md) or email, then pause while waiting for a response. Once the admin provides the answer, the app updates the setting and resumes from where it left off. 

To do this, implement the `IAskUserHandler` interface and inject it:

```plang
Start
- inject askuser, 'myaskuser'
```

Plang will look for your service in the `services/myaskuser` folder. Your service should implement the following method:

```csharp
public async Task<bool> Handle(AskUserException ex)
```

After processing the logic, call:

```csharp
await ex.InvokeCallback(value);
```

Here, `value` is the expected response from the user. For example, when creating a database connection, the response can be in natural language, and the LLM will map it correctly to establish the connection.

You can check out the [AskUserMessage service](https://github.com/PLangHQ/services/tree/main/PLang.AskUserMessage) already in the git repo


## Further Reading

For more information on creating your own services, refer to the [Services Documentation](./Services.md).

This documentation provides a comprehensive overview of how to manage settings in Plang, from basic retrieval to advanced customization. By following these guidelines, you can effectively manage configuration values in your Plang applications.