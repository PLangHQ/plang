namespace PLang.Services.SettingsService
{
	/// <summary>
	/// A database in the shared folder holds keys or llm requests, so only the user it belongs to may read it:
	/// the file 600 and its two folders (<c>&lt;name&gt;/.db</c>) 700. Windows keeps the access rules of the folder.
	/// </summary>
	public static class PrivateDatabase
	{
		private const UnixFileMode FileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
		private const UnixFileMode FolderMode = FileMode | UnixFileMode.UserExecute;

		/// <summary>Creates the database file when it is missing, and tightens one that others can read.</summary>
		public static void Ensure(string dbPath)
		{
			var folder = Path.GetDirectoryName(dbPath)!;
			Directory.CreateDirectory(folder);
			// Made before anything is written to it. SQLite gives its journal files the mode of the database.
			if (!File.Exists(dbPath))
			{
				using (new FileStream(dbPath, System.IO.FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite)) { }
			}

			if (OperatingSystem.IsWindows()) return;

			Restrict(Path.GetDirectoryName(folder)!, FolderMode);
			Restrict(folder, FolderMode);
			Restrict(dbPath, FileMode);
		}

		private static void Restrict(string path, UnixFileMode mode)
		{
			if (OperatingSystem.IsWindows()) return;
			try
			{
				if (File.GetUnixFileMode(path) != mode) File.SetUnixFileMode(path, mode);
			}
			catch (UnauthorizedAccessException)
			{
				// Another user's database that this one was given access to: its mode is the owner's to set.
			}
		}
	}
}
