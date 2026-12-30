using PLang;
using System.Runtime.InteropServices;
using app.Utils;
using Path = System.IO.Path;

using var cts = new CancellationTokenSource();

RegisterStartupParameters.Register(args);

// The first Ctrl+C, or the service being stopped (SIGTERM), cancels the run: its actors' tasks end Cancelled and the run
// ends with them. A second one exits at once.
Console.CancelKeyPress += (_, e) => { e.Cancel = true; Stop(130); };
using var terminated = PosixSignalRegistration.Create(PosixSignal.SIGTERM, signal => { signal.Cancel = true; Stop(143); });

void Stop(int code)
{
	if (cts.IsCancellationRequested) Environment.Exit(code);
	cts.Cancel();
}

var executor = new Executor(Path.GetFullPath(Environment.CurrentDirectory));
global::app.data.@this result;
try { result = executor.Start(args, cts.Token).GetAwaiter().GetResult(); }
// a run refused before there is an app to answer it
catch (global::app.error.AppException refused)
{
	Console.Error.WriteLine(refused.Error.ToString());
	return 1;
}
// Process-boundary last resort (the permitted Console.* exception): a failed run the app could not
// show (the error show itself failed, or the app never started) must surface here, or it exits
// silently and nothing reports why. A shown failure is not printed twice.
if (!result.Success && result.Error != null && !result.Properties.Contains("shown"))
{
	Console.Error.WriteLine(result.Error.ToString());
}
return result.Success ? 0 : 1;
