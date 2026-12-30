Host — the name the server answers for, as the step writes it; left out when the step names none.
Port — the port it listens on, a number.
Certificate — the file of its https certificate, only when the step names one.
Key — the file of the certificate's private key, only when the step names one.
OnStart — the goal that sets the server up · say: `on start call X` · builder: a goal.call held by this action. It is an option of the start, never an event (on.event) and never a goal.call beside it; `on start call X size=%size%` gives the call its Parameter.
