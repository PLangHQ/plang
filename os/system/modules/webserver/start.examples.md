Step text: `start webserver, port 8080, on start call Configure`
Formal: `webserver.start(Port=8080, OnStart=goal.call(Name="Configure"))`

Step text: `start webserver, host example.com, port 443, certificate "/cert/chain.pem", key "/cert/key.pem", on start call Configure, write to %server%`
Formal: `webserver.start(Host="example.com", Port=443, Certificate="/cert/chain.pem", Key="/cert/key.pem", OnStart=goal.call(Name="Configure")); variable.set(Name=%server%, Value=%!data%)` — the trailing `write to %server%` is its own action and holds the running server.
