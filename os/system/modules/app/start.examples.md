`app.start` runs another app: the app in the folder `Path` names, made as a sub app of the one running the step. `Goal` is the goal it runs; each named value after it is one of the app's variables (`Variable`); a setting's path is one of its settings (`Setting`); `debug`, `test` and `build` are its modes (`Mode`).

Step text: `run app '/myapp'`
Formal: `app.start(Path="/myapp")`

Step text: `run app '/myapp', goal=Process, name="x"`
Formal: `app.start(Path="/myapp", Goal="Process", Variable={name: "x"})`

Step text: `start app %folder% in debug mode`
Formal: `app.start(Path=%folder%, Mode={debug: true})`

Step text: `run app '/myapp' with channel format plang`
Formal: `app.start(Path="/myapp", Setting={"channel.setting.format": "plang"})`
