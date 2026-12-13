using Dapper;
using Microsoft.Extensions.Logging;
using Microsoft.Data.Sqlite;
using Newtonsoft.Json;
using PLang.Interfaces;
using PLang.Models;
using PLang.Utils;
using System.Data;

namespace PLang.Services.LlmService
{
	public class LlmCaching
	{
		private readonly IPLangFileSystem fileSystem;
		private readonly ISettings settings;
		private readonly ILogger? logger;
		private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> unusableCaches = new();

		public LlmCaching(IPLangFileSystem fileSystem, ISettings settings, ILogger logger) : this(fileSystem, settings)
		{
			this.logger = logger;
		}

		/// <summary>The app the cache, and the count of llm calls, belong to.</summary>
		public string RootDirectory => fileSystem.RootDirectory;

		public LlmCaching(IPLangFileSystem fileSystem, ISettings settings)
		{
			this.fileSystem = fileSystem;
			this.settings = settings;
		}

		private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> tablesCreated = new();
		private static readonly object createLock = new();

		// Goals build in parallel and each asks the cache. The file used to be made with File.Create, and a goal that
		// opened it while another still held that handle failed with "being used by another process", which stopped
		// the build. SQLite makes the file itself; the table is made once per file, under a lock.
		private void CreateLlmCacheTable(string datasource)
		{
			if (tablesCreated.ContainsKey(datasource)) return;
			lock (createLock)
			{
				if (tablesCreated.ContainsKey(datasource)) return;

				var dbPath = datasource.Between("=", ";");
				string dirName = Path.GetDirectoryName(dbPath)!;
				if (!Directory.Exists(dirName))
				{
					var dir = Directory.CreateDirectory(dirName);
					dir.Attributes = FileAttributes.Directory | FileAttributes.Hidden;
				}
				PLang.Services.SettingsService.PrivateDatabase.Ensure(dbPath);
				CreateTable(datasource);
				tablesCreated[datasource] = true;
			}
		}

		private static void CreateTable(string datasource)
		{
			using (IDbConnection connection = new SqliteConnection(datasource))
			{
				string sql = $@"CREATE TABLE IF NOT EXISTS LlmCache (
					Id INTEGER PRIMARY KEY,
					Hash TEXT NOT NULL,
					LlmQuestion TEXT NOT NULL,
					Created DATETIME DEFAULT CURRENT_TIMESTAMP,
					LastUsed DATETIME DEFAULT CURRENT_TIMESTAMP
				);
				CREATE UNIQUE INDEX IF NOT EXISTS idx_hash ON LlmCache (Hash);
				";
				connection.Execute(sql);

			}
		}

		public string GetStringToHash(LlmRequest question)
		{
			return question.type + JsonConvert.SerializeObject(question.promptMessage).ComputeHash().Hash + question.model + question.maxLength + question.top_p + question.frequencyPenalty + question.presencePenalty + question.temperature + question.scheme;
		}

		public LlmRequest? GetCachedQuestion(string appId, LlmRequest question)
		{
			var hash = GetStringToHash(question).ComputeHash().Hash;
			try
			{
				return GetLlmRequestCache(appId, hash);
			}
			catch (Exception ex)
			{
				WarnCacheUnusable(appId, ex);
				return null;
			}
		}

		// The cache only saves llm calls; a cache that cannot be read or written never stops the call itself.
		private void WarnCacheUnusable(string? appId, Exception ex)
		{
			var dataSource = GetSharedDataSourcePath(appId);
			if (!unusableCaches.TryAdd(dataSource, true)) return;

			var message = $"The llm cache at {dataSource.Between("=", ";")} cannot be used, so llm answers are not cached: {ex.Message.TrimEnd('.')}. " +
				$"Give the user running plang write access to {fileSystem.SharedPath}, or point the environment variable sharedpath to a folder it can write to.";
			if (logger != null) logger.LogWarning(message);
			else Console.Error.WriteLine(message);
		}
		public string GetSharedDataSourcePath(string? appId)
		{
			appId = appId ?? settings.AppId;
			string dataSourcePath = Path.Join(fileSystem.SharedPath, appId, ".db", "system.sqlite");
				
			string dataSource = $"Data Source={dataSourcePath};";
			return dataSource;
			
		}
		public void SetCachedQuestion(string appId, LlmRequest question)
		{
			var hash = GetStringToHash(question).ComputeHash().Hash;
			try
			{
				SetLlmRequestCache(appId, hash, question);
			}
			catch (Exception ex)
			{
				WarnCacheUnusable(appId, ex);
			}
		}

		public LlmRequest? GetLlmRequestCache(string appId, string hash)
		{
			var shareDataSourcePath = GetSharedDataSourcePath(appId);
			CreateLlmCacheTable(shareDataSourcePath);
			using (IDbConnection connection = new SqliteConnection(shareDataSourcePath))
			{
				var cache = connection.QueryFirstOrDefault<dynamic>("SELECT * FROM LlmCache WHERE Hash=@hash", new { hash });
				if (cache == null) return null;

				connection.Execute("UPDATE LlmCache SET LastUsed=CURRENT_TIMESTAMP WHERE Id=@id", new { id = cache.Id });
				return JsonConvert.DeserializeObject<LlmRequest>(cache.LlmQuestion);
			}
		}
		public void SetLlmRequestCache(string appId, string hash, LlmRequest llmQuestion)
		{
			var shareDataSourcePath = GetSharedDataSourcePath(appId);
			CreateLlmCacheTable(shareDataSourcePath);
			using (IDbConnection connection = new SqliteConnection(shareDataSourcePath))
			{
				var cache = connection.QueryFirstOrDefault<dynamic>("SELECT * FROM LlmCache WHERE Hash=@hash", new { hash });
				var serialized = JsonConvert.SerializeObject(llmQuestion);

				// An answer is only written for a request that went to the model, which is either a miss or
				// a request that asked to skip the cache (Reload). The latest answer replaces the old one,
				// or the next build of the same request would read the answer that was just replaced.
				if (cache != null)
				{
					connection.Execute("UPDATE LlmCache SET LlmQuestion=@llmQuestion, LastUsed=CURRENT_TIMESTAMP WHERE Id=@id",
						new { llmQuestion = serialized, id = (long)cache.Id });
					return;
				}

				connection.Execute("INSERT INTO LlmCache (Hash, LlmQuestion) VALUES (@hash, @llmQuestion)",
						new { hash, llmQuestion = serialized });
			}
		}
	}
}
