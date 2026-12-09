# Plang Runtime and Builder Parameters Guide

Welcome to the Plang runtime and builder parameters guide. This document provides detailed instructions on how to start the Plang runtime with various parameters and how to build your Plang projects effectively.

## Starting the Plang Runtime

### Default Execution
To run Plang without any specific parameters, which by default executes the `Start.goal` file, use the following command:

```bash
plang
```

### Running a Specific Goal File
If you wish to execute a specific goal file, specify the path to the file as follows:

```bash
plang /path/to/file
```

## Building Your Project

To build your Plang project, use the following command:

```bash
plang build
```

## Optional Parameters

Plang supports several optional parameters that enhance its functionality and debugging capabilities:

- **`--debug`**: Initiates a debug session. This parameter creates an event folder at `/events/external/plang/runtime` and binds an event before each step. Debug data is sent to `localhost:60877`, which is typically the web server run by VS Code. For more details, refer to the [Debug documentation](Debug.md).

- **`--csdebug`**: Starts a debug session using the CLR engine, allowing you to debug the Plang source code. Ensure your project is set up in Visual Studio. For more information, see the [Debug documentation](Debug.md).

- **`--detailerror`**: By default, the runtime displays limited error information. Use this parameter to obtain more detailed error messages when running from the console.

- **`--llmservice`**: Specifies the language model service to use, either `plang` or `openai`. The default is `plang`. If you have an OpenAI key, you can use this parameter. For further details, see the [Plang or OpenAI documentation](PlangOrOpenAI.md).

- **`--version`**: Displays the version of Plang you are running. No Plang code is executed with this parameter.

- **`--logger`**: Sets the logging level. Options include `error`, `warning`, `info`, `debug`, and `trace`. The default is `warning` at runtime and `information` at builder runtime.

- **`--goal`**: Builds one goal file, or every goal file under a folder, and nothing else: `plang build --goal=tests/Demo.goal` or `plang build --goal=admin`. The path is relative to the project root, the working directory you start the build in. Without the flag the whole app is built, setup goals included; with it the setup loop is skipped, so use it for the goal you are working on, not for a schema change.

- **`--rebuild`**: Builds one step again, without the llm cache: `plang build --rebuild=Start.goal:12`. The line is as in
  an error message (the step's first line, or a line it continues on); the goal file is relative to the app, as with
  `--goal`. Nothing else is built again. Give it more than once for several steps. A line that is not a step, or
  `--rebuild` without `<goal file>:<line>`, is an error. More in [Building.md](Building.md).

- **`--allowpath`**: Folders outside the app that this run may read and write without asking, comma separated:
  `plang RunActions actionsFile=//tmp/a.json --allowpath=/tmp,/workspace`. Everything in a folder and under it is open;
  anything else outside the app still asks "is trying to access ... Do you accept that?". It holds for that run only, is
  never stored, and is never on unless given. `..` cannot leave the folder: `/tmp/../etc/hostname` still asks.

- **`--sharedpath`**: The folder for data shared by the apps on the machine, such as the llm cache:
  `--sharedpath=/srv/plang-shared`. The environment variable `sharedpath` does the same. Without either, plang uses
  `/var/lib/plang` when it can write there and `~/.local/share/plang` otherwise; see
  [Running on a server](RunningOnAServer.md#the-shared-folder).

- **`--dry-run`**: With `build`, says which steps a build would build and why, and builds nothing. Exit code 1 when
  something is to be built, 0 when not: `plang build --dry-run`. More in [Building.md](Building.md).
- **`--strictbuild`**: Ensures that every line number in goal files matches exactly. If they do not match, the step is rebuilt.

- **`--buildparallel`**: Builds goals, and the steps inside a goal, at the same time instead of one after another. **This is on by default at 6**, so you do not need the flag. Pass a number to change it, `--buildparallel=10`, or `--buildparallel=1` to go back to building one step at a time, which is what an llm account with a tight rate limit wants.

  Building a step is two LLM round trips, picking the module and then filling the function, and neither the steps of a goal nor the goals of a build feed each other, so they can go out together. The gain is wall clock on the LLM, not CPU.

  Measured on a six step goal with a cold LLM cache: 35995 ms sequential against 8865 ms with `--buildparallel=6`, so 4.1x. On a whole app with several changed goal files the two levels multiply. Always measure with a cold cache, because a warm cache serves the sequential run from disk and the same change then looks like 2.8x.

  One exception stays sequential: a goal whose text mentions `inject` is never built beside another goal. `RegisterForPLangUserInjections` writes into the DI container, which is process wide, while an injection is meant to apply to a single goal.

## Summary

This guide provides you with the necessary commands and parameters to effectively run and build your Plang projects. Whether you are debugging, building, or running specific files, the above parameters will help you tailor the Plang environment to your needs.