using Nethereum.KeyStore.Crypto;
using Newtonsoft.Json;
using PLang.Interfaces;
using PLang.Utils;
using System.Security.Cryptography;
using System.Text;

namespace PLang.Services.EncryptionService
{
	//todo: should cleanup any usage of keys, set them to null after usage
	// this is so they dont stay in memory until garbage collection
	// this needs to happen down the call stack and figure out how settings is handled
	public class Encryption : IEncryption
	{
		private readonly ISettings settings;
		
		public Encryption(ISettings settings)
		{
			this.settings = settings;
		}

		public record EncryptionKey(string PrivateKey, bool IsDefault = false, bool IsArchived = false);
		public void GenerateKey()
		{
			var keys = settings.GetValues<EncryptionKey>(this.GetType());
			if (keys.Count > 0) return;

			using (var aes = Aes.Create())
			{
				aes.GenerateKey();

				keys.Add(new EncryptionKey(Convert.ToBase64String(aes.Key), (keys.Count == 0)));

				settings.SetList(this.GetType(), keys);
			}

		}

		public void AddPrivateKey(string privateKey)
		{
			var keys = settings.GetValues<EncryptionKey>(this.GetType());
            if (keys.FirstOrDefault(p => p.PrivateKey == privateKey) == null)
            {
				keys.Add(new EncryptionKey(privateKey, keys.Count == 0));
				settings.SetList(this.GetType(), keys);
			}
		}

		public string GetKeyHash()
		{
			var key = GetKey();
			return key.PrivateKey.ComputeHash().Hash;
		}

		private EncryptionKey GetKey(string? keyHash = null)
		{
			var keys = settings.GetValues<EncryptionKey>(this.GetType());
			if (keys.Count == 0)
			{
				GenerateKey();
				keys = settings.GetValues<EncryptionKey>(this.GetType());
			}

			EncryptionKey? key;
			if (keyHash != null)
			{
				key = keys.FirstOrDefault(p => p.PrivateKey.ComputeHash().Hash == keyHash);
			}
			else
			{
				key = keys.FirstOrDefault(p => p.IsDefault);
			}
			if (key != null) return key;

			throw new Exception("Key to decrypt could not be found");
		}

		// AES-256-GCM: "v2:" + base64(nonce | ciphertext | tag), with "v2:" as associated data. Text without the prefix
		// is the earlier AES-CBC format, which is still read.
		public const string V2Prefix = "v2:";
		private const int NonceSize = 12;
		private const int TagSize = 16;
		private static readonly byte[] V2AssociatedData = Encoding.ASCII.GetBytes(V2Prefix);

		public string Encrypt(object data, string? keyHash = null)
		{
			var json = JsonConvert.SerializeObject(data);
			byte[] plain = Encoding.UTF8.GetBytes(json);
			var key = Convert.FromBase64String(GetKey(keyHash).PrivateKey);

			var nonce = RandomNumberGenerator.GetBytes(NonceSize);
			var result = new byte[NonceSize + plain.Length + TagSize];
			using (var aes = new AesGcm(key, TagSize))
			{
				aes.Encrypt(nonce, plain, result.AsSpan(NonceSize, plain.Length), result.AsSpan(NonceSize + plain.Length, TagSize), V2AssociatedData);
			}
			Buffer.BlockCopy(nonce, 0, result, 0, NonceSize);
			CryptographicOperations.ZeroMemory(key);

			return V2Prefix + Convert.ToBase64String(result);
		}

		/// <summary>
		/// Every failure (a wrong key, a changed or broken text, bad padding, text that is not json) throws the same
		/// exception with the same message, so a caller cannot tell them apart. Telling bad padding apart is what makes
		/// a padding oracle on the earlier CBC format.
		/// </summary>
		public T Decrypt<T>(string data, string? keyHash = null)
		{
			var key = Convert.FromBase64String(GetKey(keyHash).PrivateKey);
			try
			{
				var plain = data.StartsWith(V2Prefix, StringComparison.Ordinal) ? DecryptV2(data, key) : DecryptCbc(data, key);
				var result = JsonConvert.DeserializeObject<T>(Encoding.UTF8.GetString(plain));
				if (result != null) return result;
			}
			catch
			{
			}
			finally
			{
				CryptographicOperations.ZeroMemory(key);
			}
			throw new CryptographicException("Could not decrypt data");
		}

		private static byte[] DecryptV2(string data, byte[] key)
		{
			var all = Convert.FromBase64String(data.Substring(V2Prefix.Length));
			if (all.Length < NonceSize + TagSize) throw new CryptographicException();
			int cipherLength = all.Length - NonceSize - TagSize;
			var plain = new byte[cipherLength];
			using var aes = new AesGcm(key, TagSize);
			aes.Decrypt(all.AsSpan(0, NonceSize), all.AsSpan(NonceSize, cipherLength), all.AsSpan(NonceSize + cipherLength, TagSize), plain, V2AssociatedData);
			return plain;
		}

		private static byte[] DecryptCbc(string data, byte[] key)
		{
			byte[] allBytes = Convert.FromBase64String(data);
			const int ivSize = 16;
			if (allBytes.Length <= ivSize) throw new CryptographicException();
			using var aes = Aes.Create();
			aes.Key = key;
			aes.IV = allBytes[..ivSize];
			using var decryptor = aes.CreateDecryptor();
			return decryptor.TransformFinalBlock(allBytes, ivSize, allBytes.Length - ivSize);
		}

		public string GetPrivateKey(string? keyHash = null)
		{
			var key = GetKey(keyHash);
			return key.PrivateKey;
		}
	}
}
