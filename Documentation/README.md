


# Plang Programming Language

![Plang Logo](https://plang.is/android-chrome-192x192.png)

***Plang is a general-purpose programming language that allows developers to write code in natural human language.***

[Download Plang](https://github.com/PLangHQ/plang/releases) | [Discord](https://discord.gg/A8kYUymsDD) | [Twitter](https://twitter.com/planghq) | [Youtube](https://www.youtube.com/@plangHQ) | [Podcast](https://podcasters.spotify.com/pod/show/plang/)


## Introduction

Plang is a programming language written in natural human language.

Plang is a new type of programming language that provides various features over other operation programming languages. It has built in Identity, built in database, built in messaging, solves syncing between device, and more. 

Plang provides the developer with features that he already is familiar with such as variables, condition and for statements as well as powerfull standard library, and plang is easily extendable.

Plang provides increased security and privacy to both developer and users of their application, for free.

## Quick intro

In Plang, you write in natural language, meaning you can code in any spoken language. This makes it incredibly accessible and easy to understand, even for those who are new to programming.

For example, let's [create an app](https://github.com/PLangHQ/plang/blob/main/Documentation/blogs/QuickIntro.md) that reads data from a web service and inserts that data into a database.

```plang
LoadPosts
- get https://jsonplaceholder.typicode.com/posts/, write to %posts%
- go through %posts%, call InsertPost 

InsertPost
- insert into posts, %item.title%, %item.body%
```

This is straightforward. While there are a few [basic rules](https://github.com/PLangHQ/plang/blob/main/Documentation/Rules.md), Plang eliminates the need for strict syntax, making it intuitive and easy to use. 

## Why Plang?

Plang is a high-level, natural language programming framework that simplifies coding by allowing developers to define business logic in plain language. 

It reduces complexity and bridges the gap between business and technical teams, making it easier to maintain, modify, and understand software. By focusing on goals and steps, Plang abstracts much of the low-level coding, enabling faster development, reduced bugs, and more secure applications, especially in data-sensitive areas

## Screenshot
Below is a screenshot from the developer tool (IDE) while coding in Plang

![Plang IDE](./IDE.png)


## Getting Started

For initial steps and guidance, see **[Getting Started with plang](https://github.com/PLangHQ/plang/blob/main/Documentation/GetStarted.md)** or jump straight to the **[Tutorial](https://github.com/PLangHQ/plang/blob/main/Documentation/Todo_webservice.md)**.

## Usage

Explore plang's features and capabilities:

- **Basics for everybody**
    - **[Install Plang](https://github.com/PLangHQ/plang/blob/main/Documentation/Install.md)**: You start by installing Plang before anything.
    - **[Development Environment (IDE)](https://github.com/PLangHQ/plang/blob/main/Documentation/IDE.md)**: This is where you write your code. Makes sure to setup your development environment.
    - **[Rules](https://github.com/PLangHQ/plang/blob/main/Documentation/Rules.md)**: The basic rules to follow when writing plang code.
- **Basics for beginners to programming**
    - **[Variables](https://github.com/PLangHQ/plang/blob/main/Documentation/Variables.md)**: Learn about `%variables%` in plang and how to use them.
    - **[How long a variable lives](https://github.com/PLangHQ/plang/blob/main/Documentation/VariableLifetime.md)**: a run, a called goal, `dont wait`, `return`, and when a started program or a stream is closed.
    - **[Conditions](https://github.com/PLangHQ/plang/blob/main/Documentation/Conditions.md)**: Understanding `if` statements and conditional logic in plang.
    - **[Loops](https://github.com/PLangHQ/plang/blob/main/Documentation/Loops.md)**: Explore how to go through a list of data
    - **[Date & Time](https://github.com/PLangHQ/plang/blob/main/Documentation/Time.md)**: How you work with `%Now%`, the date and time of the system
    - **[Usage counts](https://github.com/PLangHQ/plang/blob/main/Documentation/Usage.md)**: `--usage` counts executed steps and goal runs; read them from the datasource `plang/__usage__`.
- **Tutorials**
    Create a simple Todo app to get familiar with rules and ability of plang
    - **[1. Todo Webservice](https://github.com/PLangHQ/plang/blob/main/Documentation/Todo_webservice.md)**: Simple webservice. Learn how to setup webserver, api and database
    - **[2. Todo LLM](https://github.com/PLangHQ/plang/blob/main/Documentation/Todo_Llm.md)**: How to use LLM in plang
    - **[3. Todo Identity](https://github.com/PLangHQ/plang/blob/main/Documentation/Todo_Identity.md)**: Learn to use `%Identity%`
    - **[4. Todo GUI](https://github.com/PLangHQ/plang/blob/main/Documentation/Todo_UI.md)**: Learn about how you create GUI (early alpha)
    - **[5. Todo New approach](https://github.com/PLangHQ/plang/blob/main/Documentation/todo_new_approch.md)**: Learn how you can rething User Experince with Plang    
- **For everybody**
    - **[Debugging](https://github.com/PLangHQ/plang/blob/main/Documentation/Debug.md)**: Learn how to debug when programming in the plang language
    - **[Examples](https://github.com/PLangHQ/plang/tree/main/Tests)**: See list of plang code examples, it can help you get started    
    - **[Apps](https://github.com/PLangHQ/apps/)**: See list of available apps, written in plang. Great for learning.
- **Advanced**
    - **Core**
        - **[Identity](https://github.com/PLangHQ/plang/blob/main/Documentation/Identity.md)**: What is Identity and why is it so important
        - **[Private keys](https://github.com/PLangHQ/plang/blob/main/Documentation/PrivateKeys.md)**: What private keys are in the system and where are they stored.
        - **[Settings](https://github.com/PLangHQ/plang/blob/main/Documentation/Settings.md)**: How to store and use settings in your app such as API keys and other sensitive data.
        - **[Encryption](https://github.com/PLangHQ/plang/blob/main/Documentation/Encryption.md)**: Encrypt values with a key the app is given (`encrypt %x% with key %key%`), or with the app's own key.
        - **[Error Handling](https://github.com/PLangHQ/plang/blob/main/Documentation/ErrorHandler.md)**: How to handle errors in Plang
        - **[Cache Handling](https://github.com/PLangHQ/plang/blob/main/Documentation/CachingHandler.md)**: How to cache in Plang 
        - **[Events](https://github.com/PLangHQ/plang/blob/main/Documentation/Events.md)**: Learn about event-driven programming in plang. 
        - **[Iroh](https://github.com/PLangHQ/plang/blob/main/Documentation/Iroh.md)**: Tell another plang app what to do, peer to peer by key: listen, connect, push and pull, and a peer that goes away.
        - **[Named pipe](https://github.com/PLangHQ/plang/blob/main/Documentation/NamedPipe.md)**: Call goals of a running app on the same machine, from another plang app or bash, signed by default, in a few milliseconds.
        - **[Screen and web views](https://github.com/PLangHQ/plang/blob/main/Documentation/Screen.md)**: The app's own window with its html page and web pages drawn inside its elements: tabs, address bar, history and downloads built by the app.
        - **[Kiosk browser](https://github.com/PLangHQ/plang/blob/main/Documentation/KioskBrowser.md)**: A full screen browser on a counter or kiosk machine: the step, the profile that keeps the identity, and running it on Windows.
    - **Runtime**
        - **[Runtime Lifecycle](https://github.com/PLangHQ/plang/blob/main/Documentation/RuntimeLifecycle.md)**: Sequence of operations when running plang           
        - **[Startup parameters](https://github.com/PLangHQ/plang/blob/main/Documentation/StartupParameters.md)**: Lists out what parameters can be injected at startup
    - **Builder**
        - **[Building plang code](https://github.com/PLangHQ/plang/blob/main/Documentation/Building.md)**: What the builder decides and what the llm writes, the commands, writing steps that build first time, building several files at once, and what to verify.
    - **Writing an app that works the first time**
        - **[Web server](https://github.com/PLangHQ/plang/blob/main/Documentation/Webserver.md)**: The web server and its events, routes, which requests carry the identity, calling a route from a script, and testing with a real browser. How pages are built is in Patterns.
        - **[Identity in the browser](https://github.com/PLangHQ/plang/blob/main/Documentation/IdentityInTheBrowser.md)**: Where the identity comes from in a browser, which requests carry it, and what that decides about the first page load, sign in, images and webhooks.
        - **[ask user](https://github.com/PLangHQ/plang/blob/main/Documentation/AskUser.md)**: Why `ask user` is `Console.ReadLine`, what survives the answer on a stateless web request and what does not, how the callback resumes the goal, and why a form is one shot.
        - **[Setup and migrations](https://github.com/PLangHQ/plang/blob/main/Documentation/SetupAndMigrations.md)**: Setup.goal is a log of what already happened, the two run once mechanisms, and why editing a create statement is not a migration.
        - **[Writing steps that build](https://github.com/PLangHQ/plang/blob/main/Documentation/WritingStepsThatBuild.md)**: One checked wording for each common task (variables, files, database, conditions, loops, errors, cache) and the function each one becomes.
        - **[Check the build](https://github.com/PLangHQ/plang/blob/main/Documentation/CheckTheBuild.md)**: The `.pr` file is what a step will do. How to see what each step became, what to look for, and how to reword a step that became the wrong thing.
        - **[Pitfalls](https://github.com/PLangHQ/plang/blob/main/Documentation/Pitfalls.md)**: Steps that build to the wrong thing, values and methods that surprise, variables between goals; each with the wording that works.
        - **[Writing goals that behave](https://github.com/PLangHQ/plang/blob/main/Documentation/WritingGoals.md)**: One decision per goal, why `end goal` inside an `if` is a trap, and what a called goal shares with its caller.
        - **[Talking to an api](https://github.com/PLangHQ/plang/blob/main/Documentation/TalkingToAnApi.md)**: Keys with a dash in them, form and multipart posts, webhooks, and the mock that quietly stops matching.
        - **[Running a program](https://github.com/PLangHQ/plang/blob/main/Documentation/Process.md)**: `terminal` and `start terminal`, `%t.output%` / `%t.error%` / `%t.exitcode%`, input and environment, a goal for each output line, `write out ... to %t%`, stop, and reaching it from other goals.
        - **[Running on your own server](https://github.com/PLangHQ/plang/blob/main/Documentation/RunningOnAServer.md)**: Runtime and app on a linux box, systemd, TLS straight from plang with no proxy, deploys, a watchdog, and rollback.
        - **[Patterns](https://github.com/PLangHQ/plang/blob/main/Documentation/patterns/README.md)**: The recommended way to solve the problems every app has: the page layout, updating part of a page, who the visitor is, slow goals, and more. Read the list before you write an app.
        - **[Recommended app structure](https://github.com/PLangHQ/plang/blob/main/Documentation/RecommendedAppStructure.md)**: Four levels, from a console app to a web app with real users and data, and what each level adds.
        - **[Deploying a new version](https://github.com/PLangHQ/plang/blob/main/Documentation/Deploy.md)**: A new runtime or new goals on a copy of the production databases first, with mocked providers and a check that fails the deploy.
        - **[Agents](https://github.com/PLangHQ/plang/blob/main/Documentation/Agents.md)**: One step runs the loop, tools are goals, three events draw it; what to put in the prompt and what to attach to results.
    - **Extending the language**
        - **[Modules](https://github.com/PLangHQ/plang/blob/main/Documentation/modules/README.md)**: What a step becomes, the generated reference of every module and function, and modules that are not built in. 
        - **[Services](https://github.com/PLangHQ/plang/blob/main/Documentation/Services.md)**: Learn how flexible the plang language is, e.g. using the db engine of your choice, your own caching service and more.
        - **[3rd party libraries](https://github.com/PLangHQ/plang/blob/main/Documentation/3rdPartyLibrary.md)**: Learn how use existing .Net library in Plang.
    - **[Performance](https://github.com/PLangHQ/plang/blob/main/Documentation/Performance.md)**: What is the perfomance of plang?
    - **[Roadmap](https://github.com/PLangHQ/plang/blob/main/Documentation/Roadmap.md)**: What is the roadmap for plang? 
    - **LLM**
        - **[Use OpenAI API key or Local LLM](https://github.com/PLangHQ/plang/blob/main/Documentation/PlangOrOpenAI.md)**: Shows how to use OpenAI API directly instead of PLang LLM service. Discusses status of local LLM
        - **[Supported LLM](https://github.com/PLangHQ/plang/blob/main/Documentation/SupportedAI.md)**: List of supported LLM models    
    - **[Reserved keywords](https://github.com/PLangHQ/plang/blob/main/PLang/Utils/ReservedKeywords.cs)**: See list of reserved keywords in the language
- **Developing the Plang language**
    - **[Help us create PLang](https://github.com/PLangHQ/plang/blob/main/Documentation/PLangDevelopment.md)**: Information on how to help with development of plang programming language.
- **Examples of actual apps**
    - List of apps at https://github.com/PLangHQ/apps
    - **Doc builder** - This doc is built with plang
        - [Setup](https://github.com/PLangHQ/plang/blob/main/Documentation/Setup.goal)
        - [Start](https://github.com/PLangHQ/plang/blob/main/Documentation/Start.goal)
        - [Modules](https://github.com/PLangHQ/plang/blob/main/Documentation/Modules.goal)
    - **Static content generator** - plang.is website is built using plang
        - [Start](https://github.com/PLangHQ/plang.is/blob/main/Start.goal)

## Features

Plang comes with a wide range of features including:

- Intuitive syntax (just natural language, with some rules)
- Powerful standard library
- [Built-in Identity](https://github.com/PLangHQ/plang/blob/main/Documentation/Identity.md)
- [Efficient error handling](https://github.com/PLangHQ/plang/blob/main/Documentation/ErrorHandler.md)
- [Efficient cache handling](https://github.com/PLangHQ/plang/blob/main/Documentation/CachingHandler.md)
- [Built-in Messaging system](https://github.com/PLangHQ/plang/blob/main/Documentation/paper/README.md#messages)
- [Built-in Database](https://github.com/PLangHQ/plang/blob/main/Documentation/paper/README.md#dbmodule)
- [Dependency injection](https://github.com/PLangHQ/plang/blob/main/Documentation/Services.md)
- [User privacy](https://github.com/PLangHQ/plang/blob/main/Documentation/paper/README.md#security--privacy)
- [Verifiable code](https://github.com/PLangHQ/plang/blob/main/Documentation/paper/README.md#verifiable-code---possible)
- [Local storage of your data](https://github.com/PLangHQ/plang/blob/main/Documentation/paper/README.md#event-sourcing)
- [Sync between devices](https://github.com/PLangHQ/plang/blob/main/Documentation/paper/README.md#event-sourcing)
- [User is in control the UX](https://github.com/PLangHQ/plang/blob/main/Documentation/paper/README.md#user-interface)
- [Programing in your native tongue](https://github.com/PLangHQ/plang/blob/main/Documentation/paper/README.md#natural-language-neutral)
- [Security at another level, eliminating most problems we have today](https://github.com/PLangHQ/plang/blob/main/Documentation/paper/README.md)

## Paper

You can read the ["paper" I wrote](https://github.com/PLangHQ/plang/blob/main/Documentation/paper/README.md) while developing plang. 
It goes into detail about the language and thoughts.

## Contributing

Join our community of contributors! Learn how you can contribute on [GitHub](https://github.com/PLangHQ/plang/blob/main/Documentation/PLangDevelopment.md).

## Versioning

At version 0.1. 

## Authors and Acknowledgment

- Creator: [@ingig](https://twitter.com/ingig)
- Contributors: [See the list of contributors](https://github.com/PLangHQ/plang/blob/main/Documentation/contributors.md)

Special thanks to everyone who has developed an open source project that plang uses. ❤️

## License

plang is available under LGPL version 2.1. Details are in our [LICENSE](https://github.com/PLangHQ/LICENSE).

## Contact Information

Go to the [discussion board](https://github.com/orgs/PLangHQ/discussions), 
find us on [Discord](https://discord.gg/A8kYUymsDD)
or follow us on [Twitter](https://twitter.com/planghq)
or email [plang@plang.is](mailto:plang@plang.is)


