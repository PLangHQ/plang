using PLang.Interfaces;

namespace PLang.Utils
{
	/// <summary>
	/// The layers of system/ goals and events an app runs with: its own system/ folder, then the system/ folder of the app
	/// that started it (and of the one that started that one), then the system/ folder of the runtime. The first that has
	/// a goal or an event wins.
	/// </summary>
	public static class SystemLayers
	{
		/// <summary>The folders of the apps above a new process, nearest first, separated as in PATH.</summary>
		public const string EnvironmentVariable = "PLANG_PARENT_SYSTEM";

		/// <summary>The layer of the runtime's system folder, behind every app's.</summary>
		public const int Runtime = int.MaxValue;

		public static IReadOnlyList<string> FromEnvironment()
		{
			var value = Environment.GetEnvironmentVariable(EnvironmentVariable);
			if (string.IsNullOrEmpty(value)) return Array.Empty<string>();
			return value.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
		}

		/// <summary>What an app hands to an app it starts: its own folder, then those of the apps above it, the ones with a built system folder.</summary>
		public static IReadOnlyList<string> ForChild(IPLangFileSystem fileSystem)
		{
			return new[] { fileSystem.RootDirectory }.Concat(fileSystem.ParentAppRoots)
				.Where(HasBuiltSystem)
				.Distinct(StringComparer.OrdinalIgnoreCase)
				.ToList();
		}

		public static bool HasBuiltSystem(string appRoot)
		{
			return System.IO.Directory.Exists(Path.Join(appRoot, ".build", "system"));
		}
	}
}
