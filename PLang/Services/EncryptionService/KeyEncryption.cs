using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace PLang.Services.EncryptionService
{
	/// <summary>
	/// Encryption with a key the app gives (a password), not the app's own key in settings.
	/// AES-256-GCM, the AES key derived from the password with PBKDF2-SHA256 (600 000 iterations) and a 16 byte salt.
	/// The text is `plang-key:1:&lt;salt&gt;:&lt;nonce&gt;:&lt;ciphertext+tag&gt;`, each part base64; the version and the salt
	/// are bound in as associated data, so neither can be swapped without the decrypt failing.
	/// A derived key is kept in process memory per (password, salt), and encrypt uses one salt for the life of the
	/// process, so reading N values costs one derivation per salt and not one per value. Nothing is written to disk.
	/// </summary>
	public static class KeyEncryption
	{
		public const string Prefix = "plang-key:1:";
		private const int Iterations = 600_000;
		private const int SaltSize = 16;
		private const int NonceSize = 12;
		private const int TagSize = 16;
		private const int KeySize = 32;
		private const int MaxCachedKeys = 1000;

		private static readonly byte[] processSalt = RandomNumberGenerator.GetBytes(SaltSize);
		private static readonly ConcurrentDictionary<string, byte[]> derivedKeys = new();

		public static string Encrypt(string plaintext, string password)
		{
			var salt = processSalt;
			var key = DeriveKey(password, salt);
			var nonce = RandomNumberGenerator.GetBytes(NonceSize);
			var plain = Encoding.UTF8.GetBytes(plaintext);
			var cipher = new byte[plain.Length];
			var tag = new byte[TagSize];

			using (var aes = new AesGcm(key, TagSize))
			{
				aes.Encrypt(nonce, plain, cipher, tag, AssociatedData(salt));
			}

			var cipherAndTag = new byte[cipher.Length + TagSize];
			Buffer.BlockCopy(cipher, 0, cipherAndTag, 0, cipher.Length);
			Buffer.BlockCopy(tag, 0, cipherAndTag, cipher.Length, TagSize);
			return Prefix + Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(nonce) + ":" + Convert.ToBase64String(cipherAndTag);
		}

		/// <summary>The plaintext, or null when the text is not in this format, the password is wrong or the text was changed.</summary>
		public static string? Decrypt(string text, string password)
		{
			if (text == null || !text.StartsWith(Prefix, StringComparison.Ordinal)) return null;
			var parts = text.Substring(Prefix.Length).Split(':');
			if (parts.Length != 3) return null;

			byte[] salt, nonce, cipherAndTag;
			try
			{
				salt = Convert.FromBase64String(parts[0]);
				nonce = Convert.FromBase64String(parts[1]);
				cipherAndTag = Convert.FromBase64String(parts[2]);
			}
			catch (FormatException)
			{
				return null;
			}
			if (salt.Length != SaltSize || nonce.Length != NonceSize || cipherAndTag.Length < TagSize) return null;

			var key = DeriveKey(password, salt);
			var cipherLength = cipherAndTag.Length - TagSize;
			var plain = new byte[cipherLength];
			try
			{
				using var aes = new AesGcm(key, TagSize);
				aes.Decrypt(nonce, cipherAndTag.AsSpan(0, cipherLength), cipherAndTag.AsSpan(cipherLength), plain, AssociatedData(salt));
			}
			catch (CryptographicException)
			{
				return null;
			}
			return Encoding.UTF8.GetString(plain);
		}

		private static byte[] AssociatedData(byte[] salt)
		{
			return Encoding.ASCII.GetBytes(Prefix + Convert.ToBase64String(salt));
		}

		private static byte[] DeriveKey(string password, byte[] salt)
		{
			// The cache is keyed by a hash of salt and password, so the password itself is not kept as a dictionary key.
			var id = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Convert.ToBase64String(salt) + ":" + password)));
			if (derivedKeys.TryGetValue(id, out var cached)) return cached;

			var key = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, Iterations, HashAlgorithmName.SHA256, KeySize);
			if (derivedKeys.Count >= MaxCachedKeys) derivedKeys.Clear();
			derivedKeys[id] = key;
			return key;
		}
	}
}
