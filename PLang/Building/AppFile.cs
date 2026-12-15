using Newtonsoft.Json;
using PLang.Interfaces;

namespace PLang.Building
{
	/// <summary>
	/// .build/app.pr: what the build knows about the app as a whole. Today that is its id, a guid made by the first build
	/// and kept by every later one.
	/// </summary>
	public static class AppFile
	{
		public const string FileName = "app.pr";

		/// <summary>Makes .build/app.pr when it is missing and returns the id in it. A file that cannot be read is made again.</summary>
		public static string EnsureId(IPLangFileSystem fileSystem)
		{
			var path = fileSystem.Path.Join(fileSystem.RootDirectory, ".build", FileName);
			if (fileSystem.File.Exists(path))
			{
				try
				{
					var id = JsonConvert.DeserializeAnonymousType(fileSystem.File.ReadAllText(path), new { id = "" })?.id;
					if (!string.IsNullOrEmpty(id)) return id;
				}
				catch (JsonException) { }
			}

			var newId = Guid.NewGuid().ToString();
			fileSystem.File.WriteAllText(path, JsonConvert.SerializeObject(new { id = newId }, Formatting.Indented));
			return newId;
		}
	}
}
