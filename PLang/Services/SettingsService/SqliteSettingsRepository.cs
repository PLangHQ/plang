using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PLang.Exceptions;
using PLang.Interfaces;
using PLang.Models;
using PLang.Utils;
using System.Data;
using System.Linq.Dynamic.Core;
using System.Reflection;
using System.Text;
using PLang.Errors;
using PLang.SafeFileSystem;

namespace PLang.Services.SettingsService
{
	public class SqliteSettingsRepository : ISettingsRepository
	{
		private readonly IPLangFileSystem fileSystem;
		private readonly IPLangFileSystemFactory fileSystemFactory;
		private readonly PLangAppContext context;
		private readonly ILogger logger;
		private bool inMemory = false;
		private readonly string contextKey = "__SqliteSettingsRepository_DataSource__";
		public static Dictionary<string, IDbConnection> InMemoryDbCache = new();
		private string defaultSystemDbPath;
		private string systemDbPath;
		public SqliteSettingsRepository(IPLangFileSystemFactory fileSystemFactory, PLangAppContext context, ILogger logger)
		{
			this.fileSystem = fileSystemFactory.CreateHandler();
			if (fileSystem.RootDirectory.Equals(fileSystem.SystemDirectory))
			{
				throw new Exception($"Settings should never point to OS folder. {ErrorReporting.CreateIssueShouldNotHappen}");
			}
			this.context = context;
			this.logger = logger;
			AppContext.TryGetSwitch(ReservedKeywords.Test, out inMemory);
			// In the folder of the app, not the folder the process was started in: an app can run inside another one.
			defaultSystemDbPath = fileSystem.Path.Join(fileSystem.RootDirectory, ".db", "system.sqlite");
			systemDbPath = defaultSystemDbPath;
			context.AddOrReplace(contextKey, LocalDataSourcePath);
			
			Init();
		}
		

		public void SetSharedDataSource(string? appId = null)
		{
			if (appId != null)
			{
				var sharedPath = GetSharedDataSourcePath(appId);
				CheckSharedSettingsTable(sharedPath);
				context.AddOrReplace(contextKey, sharedPath);
				logger.LogTrace("SetSharedDataSource to " + sharedPath);
			} else
			{
				context.AddOrReplace(contextKey, LocalDataSourcePath);
			}			
		}

		

		public string DataSource
		{
			get
			{
				if (!context.TryGetValue(contextKey, out var value) || value == null) return LocalDataSourcePath;
				return value.ToString()!;
			}
		}

		public IError? SetSystemDbPath(string path)
		{
			if (string.IsNullOrEmpty(path))
			{
				return new Error("Path to system database cannot be empty",
					FixSuggestion: $@"Create your step with the path clearly defined. e.g. 
- create data source main, path: /path/to/system.sqlite");
			}
			systemDbPath = path;
			Init();
			return null;
		}

		public void ResetSystemDbPath()
		{
			systemDbPath = defaultSystemDbPath;
		}

		public bool IsDefaultSystemDbPath {
			get { return systemDbPath == defaultSystemDbPath; }
		}
		public string LocalDataSourcePath
		{
			get
			{
				if (inMemory)
				{
					string dbName = "InMemorySystemDb";
					if (!fileSystem.IsRootApp)
					{
						var path = fileSystem.RelativeAppPath.Replace(fileSystem.Path.DirectorySeparatorChar, '_');
						if (dbName != "/") dbName = path;
					}
					

					return $"Data Source={dbName};Mode=Memory;Cache=Shared;";

				}
								
				string datasource = $"Data Source={systemDbPath};";				
				
				return datasource;
			}
		}


		public string GetSharedDataSourcePath(string appId) 
		{
			if (string.IsNullOrEmpty(appId))
			{
				throw new RuntimeException("name of share data source cannot be empty");
			}

			if (inMemory)
			{
				return "Data Source=InMemorySharedDb" + appId + ";Mode=Memory;Cache=Shared;";
			}

			string sharedDataSourcePath = fileSystem.Path.Join(fileSystem.SharedPath, appId, ".db", "system.sqlite");
			return $"Data Source={sharedDataSourcePath};";
			
		}

		
		private void CreateSettingsTable(string datasource)
		{
			var dbPath = datasource.Between("=", ";");

			//only time System.IO is used in the system.
			if (!File.Exists(dbPath))
			{
				string? dirName = System.IO.Path.GetDirectoryName(dbPath);
				if (!string.IsNullOrEmpty(dirName) && !Directory.Exists(dirName))
				{
					var dir = Directory.CreateDirectory(dirName!);
					dir.Attributes = FileAttributes.Directory | FileAttributes.Hidden;
				} else if (string.IsNullOrEmpty(dirName))
				{
					if (File.Exists(dbPath))
					{
						File.Delete(dbPath);
					}
				}
				using (var fs = File.Create(dbPath)) { 
					fs.Close();
				}
			}

			using (IDbConnection connection = new SqliteConnection(datasource))
			{
				string sql = $@"
CREATE TABLE IF NOT EXISTS Settings (
    [ClassOwnerFullName] TEXT NOT NULL,
    [ValueType] TEXT NOT NULL,
    [Key] TEXT NOT NULL,
    Value TEXT NOT NULL,
    [Created] DATETIME DEFAULT CURRENT_TIMESTAMP,
	SignatureData TEXT NOT NULL,
	UNIQUE ([ClassOwnerFullName], [Key])
);
";
				int rowsAffected = connection.Execute(sql);
				if (datasource.Contains("Mode=Memory"))
				{
					var memoryCon = new SqliteConnection(datasource);
					memoryCon.Open();
					SqliteSettingsRepository.InMemoryDbCache.AddOrReplace(datasource, memoryCon);
				}
			}
		}


		public void Init()
		{
			CheckSettingsTable(LocalDataSourcePath);
		}

		private void CheckSharedSettingsTable(string dataSource)
		{
			if (!inMemory) PrivateDatabase.Ensure(dataSource.Between("=", ";"));
			CheckSettingsTable(dataSource);
		}

		private void CheckSettingsTable(string dataSource)
		{
			CreateSettingsTable(dataSource);
			using (IDbConnection connection = new SqliteConnection(dataSource))
			{
				var settingsExists = connection.Query<dynamic>("PRAGMA table_info(Settings)");
				if (settingsExists.Count() == 0)
				{
					CreateSettingsTable(dataSource);
				}
				else
				{
					var settingProperties = typeof(Setting).GetProperties(BindingFlags.Public | BindingFlags.Instance);
					if (settingProperties.Length != settingsExists.Count()) {
						ModifySettingsTable(connection, settingsExists, settingProperties);
					}
				}
			}
		}

		private void ModifySettingsTable(IDbConnection connection, IEnumerable<dynamic> settingsExists, PropertyInfo[] settingProperties)
		{
			foreach (var property in settingProperties)
			{
				// Check if the column exists in the table
				var columnExists = settingsExists.Any(row => string.Equals(row.name, property.Name, StringComparison.OrdinalIgnoreCase));

				if (!columnExists)
				{
					// If the column doesn't exist, create it
					var columnName = property.Name;
					var columnType = ConvertToSQLiteType(property.PropertyType);

					var alterTableCommand = $"ALTER TABLE Settings ADD COLUMN {columnName} {columnType};";
					connection.Execute(alterTableCommand);
				}
			}
		}

		private static string ConvertToSQLiteType(Type type)
		{
			// You can expand this method to handle more types as needed
			if (type == typeof(int) || type == typeof(long))
			{
				return "INTEGER";
			}
			else if (type == typeof(string) || type.Name == typeof(Dictionary<,>).Name || type.Name == typeof(List<>).Name)
			{
				return "TEXT";
			}
			else if (type == typeof(double) || type == typeof(float))
			{
				return "DOUBLE";
			}
			else if (type == typeof(DateTime))
			{
				return "DATETIME";
			}
			else
			{
				throw new NotSupportedException($"Type {type.Name} not supported.");
			}
		}

		


		public IEnumerable<Setting> GetSettings()
		{
			using (IDbConnection connection = new SqliteConnection(DataSource))
			{
				return connection.Query<Setting>("SELECT * FROM Settings");			
			}
		}

		public void Remove(Setting? setting)
		{
			if (setting == null) return;

			using (IDbConnection connection = new SqliteConnection(DataSource))
			{
				connection.Execute("DELETE FROM Settings WHERE [ClassOwnerFullName]=@ClassOwnerFullName AND [Key]=@Key",
					new { setting.ClassOwnerFullName, setting.Key });
				return;
			}
		}


		public void Set(Setting setting)
		{
			Set(DataSource, setting);
		}

		// The settings of the machine: one database in the shared folder for every app this user runs.
		private const string MachineName = "machine";

		public void SetMachine(Setting setting)
		{
			var machine = GetSharedDataSourcePath(MachineName);
			CheckSharedSettingsTable(machine);
			Set(machine, setting);
		}

		public Setting? GetMachine(string fullName, string key)
		{
			return GetShared(MachineName, fullName, null, key);
		}

		private static void Set(string dataSource, Setting setting)
		{
			using (IDbConnection connection = new SqliteConnection(dataSource))
			{
				// Keys match ignoring case, as in Get: a key set as "openaikey" replaces "OpenAiKey" instead of adding a
				// second row that Get never reads.
				var result = connection.QueryFirstOrDefault<dynamic>("SELECT * FROM Settings WHERE [ClassOwnerFullName]=@ClassOwnerFullName AND [Key]=@Key COLLATE NOCASE",
					new { setting.ClassOwnerFullName, setting.Key });
				if (result == null)
				{
					connection.Execute(@"INSERT INTO Settings (AppId, ClassOwnerFullName, ValueType, [Key], [Value], SignatureData, Created) 
						VALUES (@AppId, @ClassOwnerFullName, @ValueType, @Key, @Value, @SignatureData, @Created)",
						new { setting.AppId, setting.ClassOwnerFullName, setting.ValueType, setting.Key, setting.Value, setting.SignatureData, setting.Created });
				} else
				{
					connection.Execute(@"UPDATE Settings SET Value=@Value, SignatureData=@SignatureData WHERE [ClassOwnerFullName]=@ClassOwnerFullName AND [Key]=@Key COLLATE NOCASE",
						new { setting.ClassOwnerFullName, setting.Key, setting.Value, setting.SignatureData });
				}				
			}
		}

		public Setting? Get(string? fullName, string? type, string? key)
		{
			// Read only the wanted row. GetSettings() loads every setting, among them values of 100+ KB, and
			// this runs on every database step (via the data source lookup). Keys are ASCII, so SQLite NOCASE
			// matches what OrdinalIgnoreCase matched. The old scan is kept for null arguments.
			Setting? setting;
			if (fullName == null || key == null)
			{
				setting = GetSettings().FirstOrDefault(p => p.ClassOwnerFullName == fullName && p.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
			}
			else
			{
				using (IDbConnection connection = new SqliteConnection(DataSource))
				{
					setting = connection.Query<Setting>(
						"SELECT * FROM Settings WHERE [ClassOwnerFullName]=@fullName AND [Key]=@key COLLATE NOCASE ORDER BY rowid LIMIT 1",
						new { fullName, key }).FirstOrDefault();
				}
			}
			/*
			var verifiedData = signingService.VerifySignature(salt, setting.Value, "Setting", fullName, setting.Signature).Result;
			if (verifiedData == null)
			{
				logger.LogWarning($"Signature for setting {setting.Key} | {setting.ClassOwnerFullName} is not valid.");
			}
			*/
			return setting;
		}

		// Same lookup as Get, against another app's shared store, without moving DataSource there.
		public Setting? GetShared(string appId, string? fullName, string? type, string? key)
		{
			var sharedDataSource = GetSharedDataSourcePath(appId);
			var dbPath = sharedDataSource.Between("=", ";");
			try
			{
				// Reading creates nothing: what was never saved has no database.
				if (!inMemory && !File.Exists(dbPath)) return null;
				CheckSharedSettingsTable(sharedDataSource);
				using (IDbConnection connection = new SqliteConnection(sharedDataSource))
				{
					return connection.Query<Setting>(
						"SELECT * FROM Settings WHERE [ClassOwnerFullName]=@fullName AND [Key]=@key COLLATE NOCASE ORDER BY rowid LIMIT 1",
						new { fullName, key }).FirstOrDefault();
				}
			}
			catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
			{
				// An app must still run when a shared database cannot be read (another user's); the setting is then missing.
				logger.LogWarning("The shared settings at {Path} cannot be read: {Message}", dbPath, ex.Message);
				return null;
			}
		}

		public string SerializeSettings()
		{
			StringBuilder sb = new StringBuilder();
			var settings = GetSettings();
			foreach (var setting in settings)
			{
				var key = setting.ClassOwnerFullName.Replace("+", "-") + "_" + setting.Key.Replace("+", "-");
				var json = JsonConvert.SerializeObject(setting);
				sb.Append(key + "=" + json + Environment.NewLine);
			}
			return sb.ToString();
		}
	}
}
