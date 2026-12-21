namespace NetMon.Core.Interfaces;

/// <summary>Veritabanında saklanan gizli değerleri (community, v3 parolaları) şifreler ve çözer.</summary>
public interface ISecretProtector
{
    /// <summary>Düz metni şifreler. Her çağrı farklı çıktı üretir.</summary>
    string Protect(string plaintext);

    /// <summary>Şifreli değeri çözer. Eski (şifrelenmemiş) kayıtlar olduğu gibi döner.</summary>
    string Unprotect(string stored);

    /// <summary>Değer güncel anahtarla şifrelenmiş mi? Değilse (düz metin veya eski anahtar) yeniden şifrelenmelidir.</summary>
    bool IsCurrent(string stored);

    /// <summary>Güncel anahtarla şifrelenmiş değerlerin ön eki (SQL LIKE sorguları için).</summary>
    string CurrentPrefix { get; }
}
