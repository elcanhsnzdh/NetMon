using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using NetMon.Core.Interfaces;
using NetMon.Core.Options;

namespace NetMon.Infrastructure.Security;

/// <summary>
/// AES-256-GCM ile alan düzeyinde şifreleme. Saklama biçimi: <c>enc:v1:{anahtarId}:{Base64(nonce|etiket|şifreli metin)}</c>.
/// Anahtar kimliği (SHA-256'nın ilk 4 baytı) sayesinde anahtar değişiminde doğru anahtar seçilir.
/// Anahtar ve düz metin hiçbir zaman loglanmaz.
/// </summary>
public sealed class AesGcmSecretProtector : ISecretProtector
{
    private const string Prefix = "enc:v1:";
    private const int KeySize = 32, NonceSize = 12, TagSize = 16;

    private readonly string _currentId;
    private readonly Dictionary<string, byte[]> _keys = new();
    private readonly byte[] _currentKey;

    public AesGcmSecretProtector(IOptions<EncryptionOptions> options)
    {
        var o = options.Value;
        _currentKey = ParseKey(o.Key, "Encryption:Key");
        _currentId = KeyId(_currentKey);
        _keys[_currentId] = _currentKey;

        foreach (var previous in o.PreviousKeys ?? [])
        {
            var key = ParseKey(previous, "Encryption:PreviousKeys");
            _keys.TryAdd(KeyId(key), key);
        }
    }

    public string CurrentPrefix => $"{Prefix}{_currentId}:";

    public string Protect(string plaintext)
    {
        var data = Encoding.UTF8.GetBytes(plaintext);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var cipher = new byte[data.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(_currentKey, TagSize);
        // Anahtar kimliği ilişkili veri olarak doğrulanır: başka bir alana/anahtara taşınan değer çözülemez
        aes.Encrypt(nonce, data, cipher, tag, Encoding.ASCII.GetBytes(_currentId));

        var payload = new byte[NonceSize + TagSize + cipher.Length];
        nonce.CopyTo(payload, 0);
        tag.CopyTo(payload, NonceSize);
        cipher.CopyTo(payload, NonceSize + TagSize);
        return CurrentPrefix + Convert.ToBase64String(payload);
    }

    public string Unprotect(string stored)
    {
        if (!stored.StartsWith(Prefix, StringComparison.Ordinal))
            return stored; // şifrelenmemiş eski kayıt; açılışta otomatik şifrelenir

        var parts = stored[Prefix.Length..].Split(':', 2);
        if (parts.Length != 2 || !_keys.TryGetValue(parts[0], out var key))
            throw new CryptographicException("Gizli değer çözülemedi: şifreleme anahtarı bulunamadı (Encryption:Key / PreviousKeys kontrol edin).");

        byte[] payload;
        try { payload = Convert.FromBase64String(parts[1]); }
        catch (FormatException) { throw new CryptographicException("Gizli değerin saklama biçimi bozuk."); }
        if (payload.Length < NonceSize + TagSize)
            throw new CryptographicException("Gizli değerin saklama biçimi bozuk.");

        var nonce = payload.AsSpan(0, NonceSize);
        var tag = payload.AsSpan(NonceSize, TagSize);
        var cipher = payload.AsSpan(NonceSize + TagSize);
        var data = new byte[cipher.Length];

        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(nonce, cipher, tag, data, Encoding.ASCII.GetBytes(parts[0]));
        }
        catch (CryptographicException)
        {
            throw new CryptographicException("Gizli değer çözülemedi: anahtar yanlış veya veri değiştirilmiş.");
        }
        return Encoding.UTF8.GetString(data);
    }

    public bool IsCurrent(string stored) => stored.StartsWith(CurrentPrefix, StringComparison.Ordinal);

    private static byte[] ParseKey(string value, string setting)
    {
        try
        {
            var key = Convert.FromBase64String(value ?? string.Empty);
            if (key.Length == KeySize) return key;
        }
        catch (FormatException) { /* aşağıdaki hata */ }
        throw new InvalidOperationException(
            $"{setting} geçerli bir Base64 AES-256 anahtarı (32 bayt) olmalıdır. " +
            "user-secrets veya Encryption__Key ortam değişkeni kullanın. Örnek üretim: openssl rand -base64 32");
    }

    private static string KeyId(byte[] key) => Convert.ToHexString(SHA256.HashData(key).AsSpan(0, 4)).ToLowerInvariant();
}
