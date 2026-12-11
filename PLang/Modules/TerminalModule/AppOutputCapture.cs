using PLang.Errors;
using PLang.Services.OutputStream.Messages;
using PLang.Services.OutputStream.Sinks;
using System.Text.Json;

namespace PLang.Modules.TerminalModule
{
	/// <summary>
	/// Where what an app that runs inside this process writes goes: the lines of %app.output% and %app.error%, as the
	/// lines a program writes to its standard output and error.
	/// </summary>
	public sealed class AppOutputCapture(PlangProcess app) : IOutputSink
	{
		public string Id { get; } = Guid.NewGuid().ToString();
		public bool IsStateful => true;

		public Task<IError?> SendAsync(OutMessage message, CancellationToken ct = default)
		{
			switch (message)
			{
				case TextMessage text:
					app.AddOutput(Text(text.Content));
					break;
				case ErrorMessage error:
					app.AddError(error.Content);
					break;
			}
			return Task.FromResult<IError?>(null);
		}

		public Task<(object? result, IError? error)> AskAsync(AskMessage message, CancellationToken ct = default)
		{
			return Task.FromResult<(object?, IError?)>((null, new Error($"Nobody can answer: {message.Content}", Key: "CannotAsk", StatusCode: 500)));
		}

		private static string Text(object? content)
		{
			if (content == null) return "";
			return content is string text ? text : JsonSerializer.Serialize(content);
		}
	}
}
