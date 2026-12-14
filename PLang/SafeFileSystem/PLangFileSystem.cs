using Microsoft.CodeAnalysis.CSharp.Syntax;
using NBitcoin.Secp256k1;
using Newtonsoft.Json;
using PLang.Errors;
using PLang.Exceptions;
using PLang.Interfaces;
using PLang.Runtime;
using PLang.Utils;
using System.IO.Abstractions;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace PLang.SafeFileSystem
{

	public record FileAccessControl(string appName, string path, DateTime? expires = null, string? ProcessId = null);


	//[Serializable]
	public sealed class PLangFileSystem : FileSystem, IPLangFileSystem
	{
		public string Id { get; init; }

		private string rootPath;
		List<FileAccessControl> fileAccesses = new();

		public bool IsRootApp { get; private set; }
		public string RelativeAppPath { get; set; }
		// AppContext.BaseDirectory takes the process wide AppContext lock on every read, and these are
		// read on every file access check; the base directory never changes, so it is read once.
		private static readonly string systemDirectory = System.IO.Path.Join(AppContext.BaseDirectory, "system");
		private static readonly string osDirectory = System.IO.Path.Join(AppContext.BaseDirectory, "os");
		public string SystemDirectory
		{
			get
			{
				return systemDirectory;
			}
		}
		public IReadOnlyList<string> ParentAppRoots { get; set; } = PLang.Utils.SystemLayers.FromEnvironment();

		public string OsDirectory
		{
			get
			{
				return osDirectory;
			}
		}
		public string RootDirectory
		{
			get
			{
				return rootPath;
			}
			set { rootPath = value; }
		}

		// Resolved on each read, so a --sharedpath given on the command line applies to file systems that were
		// created before the arguments were read.
		public string SharedPath
		{
			get
			{
				var fromArgs = AppContext.GetData("sharedPath")?.ToString();
				if (!string.IsNullOrEmpty(fromArgs)) return fromArgs;

				var fromEnv = Environment.GetEnvironmentVariable("sharedpath");
				if (!string.IsNullOrEmpty(fromEnv)) return fromEnv;

				return defaultSharedPath.Value;
			}
		}

		private static readonly Lazy<string> defaultSharedPath = new(ResolveDefaultSharedPath);

		// The machine-wide folder when it exists and this user can write to it; the user's own data folder
		// otherwise. The machine-wide folder is created by whoever installs plang on the machine, since it needs admin rights.
		private static string ResolveDefaultSharedPath()
		{
			string machinePath;
			string userPath;
			string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
			if (OperatingSystem.IsWindows())
			{
				machinePath = System.IO.Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "plang");
				userPath = System.IO.Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "plang");
			}
			else if (OperatingSystem.IsMacOS())
			{
				machinePath = "/Library/Application Support/plang";
				userPath = System.IO.Path.Join(home, "Library", "Application Support", "plang");
			}
			else
			{
				machinePath = "/var/lib/plang";
				var xdgDataHome = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
				userPath = System.IO.Path.IsPathRooted(xdgDataHome)
					? System.IO.Path.Join(xdgDataHome, "plang")
					: System.IO.Path.Join(home, ".local", "share", "plang");
			}

			if (IsWritableDirectory(machinePath)) return machinePath;
			return userPath;
		}

		private static bool IsWritableDirectory(string path)
		{
			if (!System.IO.Directory.Exists(path)) return false;
			try
			{
				var probe = System.IO.Path.Join(path, ".plang-write-probe-" + Environment.ProcessId);
				System.IO.File.WriteAllText(probe, "");
				System.IO.File.Delete(probe);
				return true;
			}
			catch
			{
				return false;
			}
		}
		public string GoalsPath { get; private set; }
		public string BuildPath { get; private set; }
		public string DbPath { get; private set; }

		// This SafeFileSystem namespace would need some good testing
		// for now it is simply proof of concept about access control
		// SetFileAccess is a security hole
		//
		// Very basic access control, could add Access type(read, write, del), status such as blocked
		// appName is weak validation, need to find new way

		/// <inheritdoc />
		public PLangFileSystem(string appStartupPath, string relativeAppPath)
		{
			this.rootPath = System.IO.Path.GetFullPath(appStartupPath).AdjustPathToOs();
			this.RelativeAppPath = relativeAppPath.AdjustPathToOs();

			this.Id = Guid.NewGuid().ToString();

			

			DriveInfo = new PLangDriveInfoFactory(this);
			DirectoryInfo = new PLangDirectoryInfoFactory(this);
			FileInfo = new PLangFileInfoFactory(this);
			Path = new PLangPath(this);
			File = new PLangFile(this);
			Directory = new PLangDirectoryWrapper(this);
			FileStream = new PLangFileStreamFactory(this);
			FileSystemWatcher = new PLangFileSystemWatcherFactory(this);


			this.fileAccesses = new List<FileAccessControl>();
			fileAccesses.Add(new SafeFileSystem.FileAccessControl(appStartupPath, SystemDirectory, ProcessId: Id));

			this.IsRootApp = (relativeAppPath == Path.DirectorySeparatorChar.ToString());
			this.GoalsPath = this.RootDirectory;
			this.BuildPath = Path.Join(this.GoalsPath, ".build");
			this.DbPath = Path.Join(this.GoalsPath, ".db");
			
		}

		// TODO: This is a security issue, here anybody can set what ever file access.
		// There is issue with stack overflow if ISettings is injected
		// so some other solution needs to be found.
		//
		// In the mean time, big security hole available for anybody to exploit
		//
		// the file access control should be store in the apps database and not in system.sql
		// the access should be signed by the root private key, with the uri, jwt key with expiration
		// it is stored in system.sql. Now everytime he wants to access uri he can prove he has permission

		// fileAccesses are the stored grants (settings). The grants that live only for this process
		// (system folder, parent app, `give access to`, answered "yes") are not stored, so all of them are kept.
		public void SetFileAccess(List<FileAccessControl> fileAccesses)
		{
			var processFileAccesses = GetProcessFileAccess().Where(p => !fileAccesses.Contains(p)).ToList();

			this.fileAccesses = fileAccesses;
			this.fileAccesses.AddRange(processFileAccesses);
		}

		public void AddFileAccess(FileAccessControl fileAccess)
		{
			if (this.fileAccesses.Contains(fileAccess)) return;
			this.fileAccesses.Add(fileAccess);
		}

		public List<FileAccessControl> GetProcessFileAccess()
		{
			return this.fileAccesses.Where(p => p.ProcessId == Id).ToList();
		}

		public void ClearFileAccess()
		{
			this.fileAccesses.RemoveAll(p => p.path != this.SystemDirectory);
		}

		// Folders given with --allowpath when the process started: everything in them and under them is reachable without
		// asking, for this run only. Never set unless the flag is given.
		private static List<string> startupAllowedFolders = new();

		public static void SetStartupAllowedFolders(IEnumerable<string> folders)
		{
			startupAllowedFolders = folders.Select(folder =>
			{
				// `//tmp` is the plang way to write the OS root; `/tmp` on the command line already is.
				var osPath = folder.StartsWith("//") ? folder.Substring(1) : folder;
				return System.IO.Path.GetFullPath(osPath).TrimEnd(System.IO.Path.DirectorySeparatorChar);
			}).Where(f => f.Length > 0).ToList();
		}

		private static bool IsInStartupAllowedFolder(string realPath)
		{
			return startupAllowedFolders.Any(folder => IsInside(realPath, RealPath(folder)));
		}

		/// <summary>True when the path is the folder or something under it (not a sibling whose name starts the same).</summary>
		private static bool IsInside(string path, string folder)
		{
			folder = folder.TrimEnd(System.IO.Path.DirectorySeparatorChar);
			if (path.Equals(folder, StringComparison.OrdinalIgnoreCase)) return true;
			return path.StartsWith(folder + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// The full path with every link in it followed to its target, as the OS will open it. The part that does not exist
		/// yet (a file about to be written) is kept as written, under the real path of its existing parent.
		/// </summary>
		private static string RealPath(string path, int depth = 0)
		{
			path = System.IO.Path.GetFullPath(path);
			// A link loop: the OS refuses to open it too.
			if (depth > 40) return path;

			var root = System.IO.Path.GetPathRoot(path) ?? "";
			var parts = path[root.Length..].Split(System.IO.Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
			var current = root;
			for (int i = 0; i < parts.Length; i++)
			{
				var next = System.IO.Path.Join(current, parts[i]);
				var info = new System.IO.FileInfo(next);
				if (info.LinkTarget != null)
				{
					var target = System.IO.Path.IsPathRooted(info.LinkTarget) ? info.LinkTarget : System.IO.Path.Join(current, info.LinkTarget);
					var rest = string.Join(System.IO.Path.DirectorySeparatorChar, parts[(i + 1)..]);
					return RealPath(rest.Length == 0 ? target : System.IO.Path.Join(target, rest), depth + 1);
				}
				if (!info.Exists && !System.IO.Directory.Exists(next))
				{
					return System.IO.Path.Join(next, string.Join(System.IO.Path.DirectorySeparatorChar, parts[(i + 1)..])).TrimEnd(System.IO.Path.DirectorySeparatorChar);
				}
				current = next;
			}
			return current;
		}

		public bool IsPlangRooted(string? path)
		{
			if (string.IsNullOrWhiteSpace(path))
			{
				throw new Exception("path cannot be empty");
			}

			if (path.AdjustPathToOs().StartsWith(Path.DirectorySeparatorChar)) return true;
			return false;
		}

		public bool IsOsRooted(string path)
		{

			if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			{
				if (Regex.IsMatch(path, "^[A-Z]{1}:", RegexOptions.IgnoreCase))
				{
					return true;
				}
			}
			else if (path.StartsWith("//"))
			{
				return true;
			}
			return false;
		}


		// True when the path points into the folders that belong to the plang installation itself
		// (system, os), which every app is allowed to read no matter where the app lives.
		private bool IsUnderPlangInstallation(string path)
		{
			var candidate = path.AdjustPathToOs();
			foreach (var dir in new[] { SystemDirectory, OsDirectory })
			{
				var root = dir.AdjustPathToOs().TrimEnd(Path.DirectorySeparatorChar);
				if (candidate.Equals(root, StringComparison.OrdinalIgnoreCase)) return true;
				if (candidate.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return true;
			}
			return false;
		}

		public string ValidatePath(string? path)
		{
			if (string.IsNullOrWhiteSpace(path))
			{
				throw new Exception("path cannot be empty");
			}

			if (fileAccesses == null)
			{
				throw new Exception("File access has not been initated. Call IPLangFileSystem.Init");
			}
			// "/", the root of the disk, can be the app's folder too: it keeps its only character.
			var withoutSeparator = RootDirectory.TrimEnd(Path.DirectorySeparatorChar);
			if (withoutSeparator.Length > 0) RootDirectory = withoutSeparator;

			// The system and os folders ship with plang and sit next to the binary, not inside the
			// app. The builder reads system/modules/*.llm for every app it builds, so these paths
			// must be left alone instead of being rewritten into the app root below.
			// Without this an app could only reach them when its own directory happened to be a
			// string prefix of the binary directory: /workspace/plang could read
			// /workspace/plang-ref/... purely because one name starts with the other, while any
			// other project got its path rewritten and the build died on
			// "StepInformationSystem.llm is missing from system".
			if (IsUnderPlangInstallation(path))
			{
				return path.AdjustPathToOs();
			}

			// An OS path ("//etc/hostname"; PathHelper returns "//etc/hostname" for "//etc/hostname") is tested before the plang-rooted case,
			// because a path starting with "/" is also plang-rooted. One slash goes and the rest is the real path; outside the app it
			// reaches the access check below (FileAccessException).
			if (IsOsRooted(path))
			{
				if (path.StartsWith("//"))
				{
					path = path.Substring(1);
				}
			}
			else if (IsPlangRooted(path))
			{
				if (!path.StartsWith(RootDirectory))
				{
					path = Path.GetFullPath(Path.Join(RootDirectory, path));
				}
			}
			else
			{
				path = Path.GetFullPath(Path.Join(RootDirectory, path));
				
			}

		
			// Where the path really leads, links followed: a link inside the app (or inside a folder it was given) must not
			// reach outside it.
			var realPath = RealPath(path);
			if (!IsInside(realPath, RealPath(RootDirectory)))
			{
				var appName = RootDirectory ?? Path.DirectorySeparatorChar.ToString();

				if (fileAccesses.Count > 0)
				{
					var hasAccess = fileAccesses.FirstOrDefault(p => p.appName.ToLower() == appName.ToLower() && IsInside(realPath, RealPath(p.path))
						&& (p.expires > DateTime.UtcNow || p.ProcessId == Id));
					if (hasAccess != null) return path;
				}

				if (IsInStartupAllowedFolder(realPath)) return path;

				throw new FileAccessException(appName, realPath, $@"{appName}

	is trying to access

{realPath}

Do you accept that?

You can answer
- yes/y
- no/n
- always/a

or in more natural language, e.g. 
- yes for 30 days 
- yes forever

Your answer:
");
			}


			if (!IsPlangRooted(path) && !System.IO.File.Exists(path) && !System.IO.Directory.Exists(path))
			{
				var relativePath = path.WithoutRoot(rootPath);
				
				var osPath = Path.Join(AppContext.BaseDirectory, relativePath);
				if (System.IO.File.Exists(osPath) || System.IO.Directory.Exists(path))
				{
					path = osPath;
				}
				else
				{
					var systemPath = Path.Join(AppContext.BaseDirectory, relativePath);
					if (System.IO.File.Exists(systemPath) || System.IO.Directory.Exists(systemPath))
					{
						path = systemPath;
					}
				}
			}
			
			return path;
		}



		[Newtonsoft.Json.JsonIgnore]
		[System.Text.Json.Serialization.JsonIgnore]
		/// <inheritdoc />
		public override IDirectory Directory { get; }
		[Newtonsoft.Json.JsonIgnore]
		[System.Text.Json.Serialization.JsonIgnore]
		/// <inheritdoc />
		public override IFile File { get; }
		[Newtonsoft.Json.JsonIgnore]
		[System.Text.Json.Serialization.JsonIgnore]
		/// <inheritdoc />
		public override IFileInfoFactory FileInfo { get; }
		[Newtonsoft.Json.JsonIgnore]
		[System.Text.Json.Serialization.JsonIgnore]
		/// <inheritdoc />
		public override IFileStreamFactory FileStream { get; }
		[Newtonsoft.Json.JsonIgnore]
		[System.Text.Json.Serialization.JsonIgnore]
		/// <inheritdoc />
		public override IPath Path { get; }
		[Newtonsoft.Json.JsonIgnore]
		[System.Text.Json.Serialization.JsonIgnore]
		/// <inheritdoc />
		public override IDirectoryInfoFactory DirectoryInfo { get; }
		[Newtonsoft.Json.JsonIgnore]
		[System.Text.Json.Serialization.JsonIgnore]
		/// <inheritdoc />
		public override IDriveInfoFactory DriveInfo { get; }
		[Newtonsoft.Json.JsonIgnore]
		[System.Text.Json.Serialization.JsonIgnore]
		/// <inheritdoc />
		public override IFileSystemWatcherFactory FileSystemWatcher { get; }

	}
}
