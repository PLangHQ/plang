# CryptographicModule

Hint: `[cryptographic]`  
Type: `PLang.Modules.CryptographicModule.Program`

Encrypt, descryption and hashing & verify using bcrypt, compute Sha256Hash, generate & validate Bearer token. Not `sign file` or `verify file` (with contracts or expiry): signing a file with the app's identity is the identity module. A file hash is here only when the step gives or asks for a hash

## Methods

### AddPrivateKey

```
AddPrivateKey(String privateKey) : object
```


### ConvertFromBase64

```
ConvertFromBase64(String base64) : Byte[]
```


### ConvertToBase64

```
ConvertToBase64(String content) : String
```


### CreateSalt

```
CreateSalt(Int32 workFactor = 12) : String
```


### CreateToken

```
CreateToken(String password = null, Int32 validForSeconds = 600, String secretKeyName = null) : String
```

Creates a simple token that is valid for x seconds using HMACSHA256. When password is empty, the runtime uses password from settings


### Decrypt

```
Decrypt(String content) : Object
```

Decrypt with the app's own key from settings. A step that says `with key` uses DecryptWithKey


### DecryptWithKey

```
DecryptWithKey(String content, String key) : String
```

Decrypt a text made by `encrypt ... with key`, with the same key: `decrypt %enc% with key %key%`. Returns the text that was encrypted. A wrong key or a changed text is the error DecryptFailed (400). The key is hidden in every error and log


Examples:

- decrypt %row.value% with key %key%, write to %password% => content=%row.value%, key=%key%

### Encrypt

```
Encrypt(Object content) : String
```

Encrypt with the app's own key from settings. A step that says `with key` uses EncryptWithKey


### EncryptWithKey

```
EncryptWithKey(Object content, String key) : String
```

Encrypt with a key (password) the app gives, not the app's own key: `encrypt %x% with key %key%`. AES-256-GCM, the key derived with PBKDF2. Returns one text that fits a TEXT column. The key is hidden in every error and log. A text is encrypted as it is, anything else as json


Examples:

- encrypt %password% with key %key%, write to %enc% => content=%password%, key=%key%

### GenerateBearerToken

```
GenerateBearerToken(String uniqueString, String issuer = PLangRuntime, String audience = user, Int32 expireTimeInSeconds = 604800) : String
```


### GetBearerSecret

```
GetBearerSecret() : String
```


### GetHashOfFile

```
GetHashOfFile(String filePath, String hashAlgorithm = sha256, String encoding = base64) : String
```

The hash of a file's bytes. hashAlgorithm sha256 (default), encoding base64 (default) or hex (lower case, no dashes: the format sha256sum prints). e.g. `get sha256 hash of file "/out/x.json", hex, write to %sum%`, `hash file %path% with sha256 as hex`


Examples:

- get sha256 hash of file "/out/x.json", hex, write to %sum% => filePath="/out/x.json", hashAlgorithm="sha256", encoding="hex"

### GetPrivateKey

```
GetPrivateKey() : String
```


### GetPrivateKeyHash

```
GetPrivateKeyHash() : String
```


### Hash

```
Hash(Object variable, Nullable<Boolean> useSalt = null, String salt = null, String type = keccak256) : Object
```

Hash input. Salt is provided by language when user does not provide. hashAlgorithm: keccak256 | sha256 | bcrypt


### HashHmacShaInput

```
HashHmacShaInput(String input, String secretKey = null, Int32 hashSize = 256, String keyEncoding = text, String output = hex) : String
```

Hmac of the input text (utf-8). Hash sizes are 256, 384, 512. keyEncoding is how secretKey is written: text (default, the key's utf-8 bytes), hex (the key is hex digits, an odd number of digits gets a 0 at the end) or base64. output is hex (default, lower case) or base64 of the raw digest. Without secretKey the app's salt is the key


Examples:

- hash hmac sha256 of %msg% with secret key %key%, key is hex, output base64, write to %mac% => input="%msg%", secretKey="%key%", hashSize=256, keyEncoding="hex", output="base64", ReturnValues = %mac%

### HashIdentityString

```
HashIdentityString(String identity) : String
```

Hashes Identity string to standard hash


### HashInput

```
HashInput(Object variable, Boolean useSalt = True, String salt = null, String hashAlgorithm = keccak256) : String
```

Hash input with salt. For a password use HashPassword (bcrypt). hashAlgorithm: keccak256 | sha256 | bcrypt


### HashPassword

```
HashPassword(Object variable, Boolean returnAsString = False, Boolean useSalt = True, String salt = null, String type = bcrypt) : Object
```

Hash a password. bcrypt by default: slow on purpose, with its own salt in each hash. keccak256 and sha256 are fast hashes with the app's salt and are not for passwords. hashAlgorithm: bcrypt | keccak256 | sha256


### SetCurrentBearerToken

```
SetCurrentBearerToken(String name) : object
```


### ValidateBearerToken

```
ValidateBearerToken(String token, String issuer = PLangRuntime, String audience = user) : Boolean
```


### ValidateToken

```
ValidateToken(String token, String password = null, String secretKeyName = null) : object
```

Validates token (HMACSHA256) when password is null the runtime uses password from settings


Examples:

- validate %token% => token=%token%

### VerifyHashedValues

```
VerifyHashedValues(String text, String hash, String hashAlgorithm = bcrypt, Boolean useSalt = True, String salt = null) : Boolean
```

Verify a text, such as a password, against a hash. The kind of hash is read from the hash itself: a bcrypt hash is verified as bcrypt whatever hashAlgorithm says, and an older keccak256 or sha256 hash with the app's salt still verifies. hashAlgorithm: bcrypt | keccak256 | sha256


### VerifyHashOfFile

```
VerifyHashOfFile(String filePath, String expectedHash, String hashAlgorithm = sha256, String encoding = base64) : Boolean
```

Used to verify hash comparing file and a hash. hashAlgorithm: md5 | sha1 | sha256 | sha512. encoding: base64|hex


