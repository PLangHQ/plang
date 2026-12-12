using PLang.Models;

namespace PLang.Modules.WebViewModule
{
	/// <summary>
	/// What `open screen ..., write to %!app.desktop%` gives the app: the screen a later step takes a screenshot of, runs
	/// script on or closes. It is a handle to the running screen, so it is handed on as it is, never copied.
	/// </summary>
	public sealed class AppScreen(Screen screen) : ILiveValue
	{
		internal Screen Screen => screen;
		public string Page => screen.Page;
		public bool IsOpen => !screen.IsClosed;
	}
}
