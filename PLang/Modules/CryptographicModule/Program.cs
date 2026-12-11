using Microsoft.IdentityModel.Tokens;
using NBitcoin;
using Nethereum.ABI;
using Nethereum.Util;
using NSec.Cryptography;
using PLang.Attributes;
using PLang.Errors;
using PLang.Errors.AskUser;
using PLang.Errors.Runtime;
using PLang.Exceptions;
using PLang.Interfaces;
using PLang.Modules.ThrowErrorModule;
using PLang.Services.EncryptionService;
using PLang.Services.LlmService;
using PLang.Services.SigningService;
using PLang.Utils;
using PLang.Utils.Extractors;
using System.ComponentModel;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using static Dapper.SqlMapper;
using static PLang.Errors.AskUser.AskUserPrivateKeyExport;
using static PLang.Modules.CryptographicModule.ModuleSettings;

namespace PLang.Modules.CryptographicModule
{
	[Description("Encrypt, descryption and hashing & verify using bcrypt, compute Sha256Hash, generate & validate Bearer token. Not `sign file` or `verify file` (with contracts or expiry): signing a file with the app's identity is the identity module. A file hash is here only when the step gives or asks for a hash")]
	[Effect(Effects.None)]
	public class Program : BaseProgram, IDisposable
	{
		private readonly string CurrentBearerToken = "PLang.Modules.CryptographicModule.CurrentBearerToken";
		private readonly IEncryption encryption;
		private readonly ModuleSettings moduleSettings;
		private readonly ISettings settings;
		private readonly ILlmServiceFactory llmServiceFactory;
		private readonly IPLangFileSystem fileSystem;

		public Program(ISettings settings, IEncryptionFactory encryptionFactory,
				ILlmServiceFactory llmServiceFactory, IPLangFileSystem fileSystem) : base()
		{
			this.encryption = encryptionFactory.CreateHandler();
			this.moduleSettings = new ModuleSettings(settings);
			this.settings = settings;
			this.llmServiceFactory = llmServiceFactory;
			this.fileSystem = fileSystem;
		}


		public async Task<(string?, IError?)> GetPrivateKey()
		{
			// Will ask the user 3 questions, then uses llm to determine if the user is being scammed.
			// This should be handled by the AskUserPrivateKeyExport, this Program.cs should not know about it.
			var lockTimeout = settings.GetOrDefault(typeof(AskUserPrivateKeyExport), LockedKey, DateTime.MinValue);
			if (lockTimeout != DateTime.MinValue && lockTimeout > SystemTime.UtcNow().AddDays(-1))
			{
				return (null, new StepError($"System has been locked from exporting private keys. You will be able to export after {lockTimeout}", goalStep));
			}

			var response = settings.GetOrDefault<DecisionResponse>(typeof(AskUserPrivateKeyExport), GetType().Name, new DecisionResponse("none", "", DateTime.MinValue));
			if (response == null || response.Level == "none" || response.Expires < SystemTime.UtcNow())
			{
				var error = new AskUserPrivateKeyExport(llmServiceFactory, settings, GetType().Name);
				return (null, error);
			}

			if (response.Level.ToLower() == "low" || response.Level.ToLower() == "medium")
			{
				return (encryption.GetPrivateKey(), null);
			}

			return (null, new StepError(response.Explain, goalStep, "PrivateKeyLocked"));

		}
		public async Task<string> GetPrivateKeyHash()
		{
			return encryption.GetKeyHash();
		}

		public async Task AddPrivateKey(string privateKey)
		{
			encryption.AddPrivateKey(privateKey);
		}



		[Description("Encrypt with the app's own key from settings. A step that says `with key` uses EncryptWithKey")]
		public async Task<string> Encrypt(object content)
		{
			return encryption.Encrypt(content);
		}

		[Description("Decrypt with the app's own key from settings. A step that says `with key` uses DecryptWithKey")]
		public async Task<object> Decrypt(string content)
		{
			return encryption.Decrypt<object>(content);
		}

		[Description("Encrypt with a key (password) the app gives, not the app's own key: `encrypt %x% with key %key%`. AES-256-GCM, the key derived with PBKDF2. Returns one text that fits a TEXT column. The key is hidden in every error and log. A text is encrypted as it is, anything else as json")]
		[Example("encrypt %password% with key %key%, write to %enc%", "content=%password%, key=%key%")]
		public async Task<(string?, IError?)> EncryptWithKey(object content, string key)
		{
			SensitiveValues.AddSecret(key);
			if (string.IsNullOrEmpty(key))
			{
				return (null, new ProgramError("The key to encrypt with is empty", goalStep, function, Key: "EncryptionKeyMissing", StatusCode: 400,
					FixSuggestion: "Give the key a value before this step. An empty key is never replaced by the app's own key"));
			}
			var text = content as string ?? Newtonsoft.Json.JsonConvert.SerializeObject(content);
			return (KeyEncryption.Encrypt(text, key), null);
		}

		[Description("Decrypt a text made by `encrypt ... with key`, with the same key: `decrypt %enc% with key %key%`. Returns the text that was encrypted. A wrong key or a changed text is the error DecryptFailed (400). The key is hidden in every error and log")]
		[Example("decrypt %row.value% with key %key%, write to %password%", "content=%row.value%, key=%key%")]
		public async Task<(string?, IError?)> DecryptWithKey(string content, string key)
		{
			SensitiveValues.AddSecret(key);
			if (string.IsNullOrEmpty(key))
			{
				return (null, new ProgramError("The key to decrypt with is empty", goalStep, function, Key: "EncryptionKeyMissing", StatusCode: 400,
					FixSuggestion: "Give the key a value before this step. An empty key is never replaced by the app's own key"));
			}
			var plaintext = KeyEncryption.Decrypt(content, key);
			if (plaintext == null)
			{
				return (null, new ProgramError("The text could not be decrypted: the key is wrong, or the text is not from `encrypt ... with key` or was changed",
					goalStep, function, Key: "DecryptFailed", StatusCode: 400));
			}
			return (plaintext, null);
		}

		public async Task<string?> ConvertToBase64(string content)
		{
			if (string.IsNullOrEmpty(content)) return null;

			byte[] bytes = Encoding.UTF8.GetBytes(content);
			return Convert.ToBase64String(bytes);
		}

		public async Task<byte[]?> ConvertFromBase64(string base64)
		{
			if (string.IsNullOrEmpty(base64)) return null;

			return Convert.FromBase64String(base64);
		}

		public async Task<string> CreateSalt(int workFactor = 12)
		{
			return BCrypt.Net.BCrypt.GenerateSalt(workFactor);
		}

		[Description("Hmac of the input text (utf-8). Hash sizes are 256, 384, 512. keyEncoding is how secretKey is written: text (default, the key's utf-8 bytes), hex (the key is hex digits, an odd number of digits gets a 0 at the end) or base64. output is hex (default, lower case) or base64 of the raw digest. Without secretKey the app's salt is the key")]
		[Example("hash hmac sha256 of %msg% with secret key %key%, key is hex, output base64, write to %mac%", "input=\"%msg%\", secretKey=\"%key%\", hashSize=256, keyEncoding=\"hex\", output=\"base64\", ReturnValues = %mac%")]
		public async Task<(string?, IError?)> HashHmacShaInput(string input, string? secretKey = null, int hashSize = 256, string keyEncoding = "text", string output = "hex")
		{
			if (secretKey == null) secretKey = settings.GetSalt();
			if (string.IsNullOrEmpty(secretKey))
			{
				return (null, new ProgramError("secretKey is missing", goalStep));
			}
			if (hashSize != 256 && hashSize != 384 && hashSize != 512)
			{
				return (null, new ProgramError($"hashSize {hashSize} is not 256, 384 or 512", goalStep, function));
			}

			byte[] key;
			switch (keyEncoding.Trim().ToLowerInvariant())
			{
				case "text":
					key = Encoding.UTF8.GetBytes(secretKey);
					break;
				case "hex":
					var digits = secretKey.Trim();
					if (digits.Length % 2 == 1) digits += "0";
					try { key = Convert.FromHexString(digits); }
					catch (FormatException) { return (null, new ProgramError("secretKey is not hex", goalStep, function)); }
					break;
				case "base64":
					try { key = Convert.FromBase64String(secretKey.Trim()); }
					catch (FormatException) { return (null, new ProgramError("secretKey is not base64", goalStep, function)); }
					break;
				default:
					return (null, new ProgramError($"keyEncoding {keyEncoding} is not text, hex or base64", goalStep, function));
			}

			var digest = input.ComputeHmac(key, hashSize);
			switch (output.Trim().ToLowerInvariant())
			{
				case "hex":
					return (Convert.ToHexString(digest).ToLowerInvariant(), null);
				case "base64":
					return (Convert.ToBase64String(digest), null);
				default:
					return (null, new ProgramError($"output {output} is not hex or base64", goalStep, function));
			}
		}
		[Description("Hash a password. bcrypt by default: slow on purpose, with its own salt in each hash. keccak256 and sha256 are fast hashes with the app's salt and are not for passwords. hashAlgorithm: bcrypt | keccak256 | sha256")]
		public async Task<(object?, IError?)> HashPassword(object? variable, bool returnAsString = false, bool useSalt = true, string? salt = null, string type = "bcrypt")
		{
			return await Hash(variable, returnAsString, useSalt, salt, type);
		}

		[Description("Hash input. Salt is provided by language when user does not provide. hashAlgorithm: keccak256 | sha256 | bcrypt")]
		public async Task<(object?, IError?)> Hash(object? variable, bool? useSalt = null, string? salt = null, string type = "keccak256")
		{
			return await Hash(variable, true, useSalt, salt, type);
		}

		
		internal async Task<(object?, IError?)> Hash(object? variable, bool returnAsString = false, bool? useSalt = null, string? salt = null, string type = "keccak256")
		{
			if (variable == null) return (null, new ProgramError("Varible is empty. It cannot be empty"));
			if (variable is string)
			{
				return await HashInput(variable, useSalt ?? false, salt, type);
			}

			byte[]? bytes = variable as byte[];
			if (bytes == null)
			{
				bytes = Encoding.UTF8.GetBytes(variable.ToString());
			}

			type = type.Replace("-", "");
			if (type.Equals("sha256"))
			{
				var sha256 = new Sha256();
				byte[] hashBytes = sha256.Hash(bytes);
				if (!returnAsString) return (hashBytes, null);

				StringBuilder hashStringBuilder = new StringBuilder();
				foreach (byte b in hashBytes)
				{
					hashStringBuilder.Append(b.ToString("x2"));
				}

				return (hashStringBuilder.ToString(), null);

			}
			if (type.Equals("keccak256", StringComparison.OrdinalIgnoreCase))
			{
				var keccak = new Sha3Keccack();


				byte[] hashBytes = keccak.CalculateHash(bytes);
				if (!returnAsString) return (hashBytes, null);

				StringBuilder hashStringBuilder = new StringBuilder();
				foreach (byte b in hashBytes)
				{
					hashStringBuilder.Append(b.ToString("x2"));
				}

				return (hashStringBuilder.ToString(), null);

			}

			throw new NotImplementedException($"{type} is not implemented.");
		}

		[Description("Hash input with salt. For a password use HashPassword (bcrypt). hashAlgorithm: keccak256 | sha256 | bcrypt")]
		public async Task<(string Hash, IError? Error)> HashInput(object variable, bool useSalt = true, string? salt = null, string hashAlgorithm = "keccak256")
		{
			string input = variable.ToString();

			if (hashAlgorithm.Equals("bcrypt", StringComparison.OrdinalIgnoreCase))
			{
				// bcrypt makes its own salt for each hash; a salt that is not a bcrypt salt (the app salt, a text) is not used.
				if (salt == null || !salt.StartsWith("$2"))
				{
					salt = BCrypt.Net.BCrypt.GenerateSalt();
				}
				return (BCrypt.Net.BCrypt.HashPassword(input, salt), null);
			}
			else
			{
				if (useSalt && salt == null)
				{
					salt = settings.GetSalt();
				}

				return input.ComputeHash(hashAlgorithm, salt);
			}
		}

		[Description("Hashes Identity string to standard hash")]
		public async Task<(string, IError?)> HashIdentityString(string identity)
		{
			if (identity == null)
			{
				throw new RuntimeStepException("identity is null. It cannot be null for hashing", goalStep);
			}
			return identity.ComputeHash(mode: "keccak256", salt: settings.GetSalt());
		}

		[Description("Verify a text, such as a password, against a hash. The kind of hash is read from the hash itself: a bcrypt hash is verified as bcrypt whatever hashAlgorithm says, and an older keccak256 or sha256 hash with the app's salt still verifies. hashAlgorithm: bcrypt | keccak256 | sha256")]
		public async Task<bool> VerifyHashedValues(string text, string hash, string hashAlgorithm = "bcrypt", bool useSalt = true, string? salt = null)
		{
			if (text == null)
			{
				throw new RuntimeStepException("text is null. It cannot be null for verifying hash", goalStep);
			}
			if (string.IsNullOrEmpty(hash)) return false;

			if (hash.StartsWith("$2"))
			{
				try
				{
					return BCrypt.Net.BCrypt.Verify(text, hash);
				}
				catch (BCrypt.Net.SaltParseException)
				{
					return false;
				}
			}

			var algorithms = hashAlgorithm.Equals("bcrypt", StringComparison.OrdinalIgnoreCase)
				? new[] { "keccak256", "sha256" }
				: new[] { hashAlgorithm };

			var salts = new List<string?>();
			if (useSalt && salt == null)
			{
				var appSalt = settings.GetSalt();
				salts.Add(appSalt);
				// The first hash made in a new app used the salt with json quotes around it.
				salts.Add("\"" + appSalt + "\"");
			}
			else
			{
				salts.Add(salt);
			}

			var expected = Encoding.UTF8.GetBytes(hash);
			foreach (var algorithm in algorithms)
			{
				foreach (var s in salts)
				{
					var computed = text.ComputeHash(algorithm, s).Hash;
					if (computed != null && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(computed), expected)) return true;
				}
			}
			return false;
		}

		[Description("Used to verify hash comparing file and a hash. hashAlgorithm: md5 | sha1 | sha256 | sha512. encoding: base64|hex")]
		public async Task<(bool, IError?)> VerifyHashOfFile(string filePath, string expectedHash, string hashAlgorithm = "sha256", string encoding = "base64")
		{
			var absolutePath = GetPath(filePath);
			if (!fileSystem.File.Exists(absolutePath))
			{
				return (false, new ProgramError($"File {filePath} could not be found", goalStep, function, StatusCode: 404,
					FixSuggestion: $"Make sure that the file {filePath} exists. The absolute path to it is {absolutePath}"));
			}

			var fileBytes = await File.ReadAllBytesAsync(absolutePath);
			using var hashAlgo = EncryptionHelper.GetCryptoStandard(hashAlgorithm, expectedHash);
			var fileHashBytes = hashAlgo.ComputeHash(fileBytes);
			string fileHash = "";
			if (encoding == "hex")
			{
				// Lower case, no dashes: what sha256sum, git and every checksum list print. (BitConverter.ToString gave "AB-CD-.."
				// in upper case, which could never equal the lower-cased expected value below.)
				fileHash = Convert.ToHexString(fileHashBytes).ToLowerInvariant();
				return (fileHash.Equals(expectedHash.Replace("-", "").ToLowerInvariant()), null);
			}
			else
			{
				fileHash = Convert.ToBase64String(fileHashBytes);
			}

			int idx = expectedHash.IndexOf("-");
			if (idx != -1)
			{
				expectedHash = expectedHash.Substring(idx + 1);
			}

			// base64 is case sensitive, so it is compared as it is.
			return (fileHash.Equals(expectedHash, StringComparison.Ordinal), null);

		}

		[Description("The hash of a file's bytes. hashAlgorithm sha256 (default), encoding base64 (default) or hex (lower case, no dashes: the format sha256sum prints). e.g. `get sha256 hash of file \"/out/x.json\", hex, write to %sum%`, `hash file %path% with sha256 as hex`")]
		[Example("get sha256 hash of file \"/out/x.json\", hex, write to %sum%", "filePath=\"/out/x.json\", hashAlgorithm=\"sha256\", encoding=\"hex\"")]
		public async Task<(string? Hash, IError? Error)> GetHashOfFile(string filePath, string hashAlgorithm = "sha256", string encoding = "base64")
		{
			var absolutePath = GetPath(filePath);
			if (!fileSystem.File.Exists(absolutePath))
			{
				return (null, new ProgramError($"File {filePath} could not be found", goalStep, function, StatusCode: 404,
					FixSuggestion: $"Make sure that the file {filePath} exists. The absolute path to it is {absolutePath}"));
			}

			var fileBytes = await File.ReadAllBytesAsync(absolutePath);
			using var hashAlgo = EncryptionHelper.GetCryptoStandard(hashAlgorithm);
			var fileHashBytes = hashAlgo.ComputeHash(fileBytes);

			string fileHash = "";
			if (encoding == "hex")
			{
				// Lower case, no dashes: the format of sha256sum and of the manifests that hold file hashes.
				fileHash = Convert.ToHexString(fileHashBytes).ToLowerInvariant();
			}
			else
			{
				fileHash = Convert.ToBase64String(fileHashBytes);
			}
			return (fileHash, null);


		}

		public void Dispose()
		{
			appContext?.Remove(CurrentBearerToken);
		}

		public async Task SetCurrentBearerToken(string name)
		{
			appContext?.AddOrReplace(CurrentBearerToken, name);
		}

		public async Task<string> GetBearerSecret()
		{
			if (appContext.ContainsKey(CurrentBearerToken))
			{
				return moduleSettings.GetSecret(appContext[CurrentBearerToken].ToString()).Value;
			}
			return moduleSettings.GetDefaultSecret().Value;
		}

		public async Task<(bool, IError?)> ValidateBearerToken(string token, string issuer = "PLangRuntime", string audience = "user")
		{
			try
			{
				var bearerSecret = GetBearerSecret();
				var tokenHandler = new JwtSecurityTokenHandler();
				var validationParameters = new TokenValidationParameters
				{
					ValidateIssuer = true,
					ValidateAudience = true,
					ValidateLifetime = true,
					ValidIssuer = issuer,
					ValidAudience = audience,
					IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(GetBearerSecret().Result))
				};

				// Validate token
				ClaimsPrincipal claimsPrincipal = tokenHandler.ValidateToken(token, validationParameters, out _);

				// Token is valid
				return (true, null);
			}
			catch (Exception ex)
			{
				// Token validation failed
				return (false, new ProgramError("Invalid bearer token"));
			}
		}

		private byte[] GetKey(string? password, string? secretKeyName)
		{
			if (!string.IsNullOrWhiteSpace(password))
			{
				return Encoding.UTF8.GetBytes(password);
			}
			else
			{
				Secret secret;
				if (string.IsNullOrWhiteSpace(secretKeyName))
				{
					secret = moduleSettings.GetDefaultSecret();
					return Encoding.UTF8.GetBytes(secret.Value);
				}

				secret = moduleSettings.GetSecret(secretKeyName);
				return Encoding.UTF8.GetBytes(secret.Value);
			}
		}

		[Description("Creates a simple token that is valid for x seconds using HMACSHA256. When password is empty, the runtime uses password from settings")]
		public async Task<string> CreateToken(string? password = null, int validForSeconds = 60 * 10, string? secretKeyName = null)
		{
			byte[] key = GetKey(password, secretKeyName);
			
			var expiry = DateTime.UtcNow.AddSeconds(validForSeconds).Ticks;
			var random = Guid.NewGuid().ToString("N");

			var payload = $"{random}|{expiry}";

			using var hmac = new HMACSHA256(key);
			var signature = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload)));

			return Convert.ToBase64String(Encoding.UTF8.GetBytes($"{payload}|{signature}"));
		}

		[Description("Validates token (HMACSHA256) when password is null the runtime uses password from settings")]
		[Example("validate %token%", "token=%token%")]
		public async Task<IError?> ValidateToken(string token, string? password = null, string? secretKeyName = null)
		{
			byte[] key = GetKey(password, secretKeyName);

			string decoded;
			try
			{
				decoded = Encoding.UTF8.GetString(Convert.FromBase64String(token));
			}
			catch
			{
				return new ProgramError("Invalid token format");	
			}

			var parts = decoded.Split('|');
			if (parts.Length != 3)
			{
				return new ProgramError("Invalid token structure");
			}

			var payload = $"{parts[0]}|{parts[1]}";
			var signature = parts[2];

			using var hmac = new HMACSHA256(key);
			var expectedSignature = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload)));

			if (signature != expectedSignature)
			{
				return new ProgramError("Invalid token signature");
			}

			if (!long.TryParse(parts[1], out var expiryTicks))
			{
				return new ProgramError("Invalid token expiry");
			}

			if (DateTime.UtcNow.Ticks > expiryTicks)
			{
				return new ProgramError("Token has expired");
			}

			return null;
		}


		public async Task<string> GenerateBearerToken(string uniqueString, string issuer = "PLangRuntime", string audience = "user", int expireTimeInSeconds = 7 * 24 * 60 * 60)
		{
			var bearerSecret = await GetBearerSecret();
			var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(bearerSecret));
			var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
			var claims = new[]
			{
				new Claim(JwtRegisteredClaimNames.Sub, uniqueString),
				new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
			};

			var token = new JwtSecurityToken(
				issuer: issuer,
				audience: audience,
				claims: claims,
				expires: DateTime.UtcNow.AddSeconds(expireTimeInSeconds),
				signingCredentials: credentials
			);

			// Serialize token to a string
			var bearerToken = new JwtSecurityTokenHandler().WriteToken(token);

			return bearerToken;
		}

	}
}
