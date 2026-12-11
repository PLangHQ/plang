using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.Loader;

namespace PLang.Modules.CodeModule
{
	/// <summary>
	/// Loads the .dll a code step was compiled into. A process that keeps running while a build replaces the .dll gets the new one
	/// at the next run: an assembly loaded by path is kept by the runtime for as long as the process lives, so a changed file is
	/// loaded into a load context of its own, and the one it replaces is unloaded when nothing runs from it.
	/// </summary>
	public static class CompiledAssemblies
	{
		private sealed record Loaded(DateTime WrittenUtc, long Length, Assembly Assembly, AssemblyLoadContext Context);

		private static readonly ConcurrentDictionary<string, Loaded> loaded = new(StringComparer.Ordinal);
		private static readonly object gate = new();

		public static Assembly Load(string dllPath)
		{
			var info = new FileInfo(dllPath);
			if (!info.Exists) throw new FileNotFoundException($"Could not find {dllPath}", dllPath);

			lock (gate)
			{
				if (loaded.TryGetValue(dllPath, out var current) && current.WrittenUtc == info.LastWriteTimeUtc && current.Length == info.Length)
				{
					return current.Assembly;
				}

				var context = new AssemblyLoadContext(dllPath, isCollectible: true);
				Assembly assembly;
				// Read into memory, so the file is not held open and a build can replace it.
				using (var stream = new MemoryStream(File.ReadAllBytes(dllPath)))
				{
					assembly = context.LoadFromStream(stream);
				}

				loaded[dllPath] = new Loaded(info.LastWriteTimeUtc, info.Length, assembly, context);
				if (current != null) current.Context.Unload();
				return assembly;
			}
		}
	}
}
