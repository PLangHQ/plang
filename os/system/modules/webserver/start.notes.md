Host — the name the server answers for, as the step writes it; left out when the step names none.
Port — the port it listens on, a number; 0 when the step asks for a free one (`any free port`, `a port that is free`), and the running server then says which it got.
Certificate — the file of its https certificate, only when the step names one.
Key — the file of the certificate's private key, only when the step names one.
OnStart — the goal that sets the server up, given by every step that names one, also when all else it gives is a port · say: `on start call X`, `then call X to set it up`, `run X when it starts` · builder: a goal.call held by this action. It is an option of the start, never an event (on.event) and never a goal.call beside it; `on start call X size=%size%` gives the call its Parameter.
